using CsvHelper;
using CsvHelper.Configuration;
using GTM.Data;
using GTM.Models;
using GTM.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.IO.Compression;

namespace GTM.Services
{
    public sealed class ModelImportResult
    {
        public bool Success { get; init; }
        public string Message { get; init; } = string.Empty;
        public int? ModelId { get; init; }
    }

    public class ModelImportService
    {
        private readonly AppDbContext _db;
        private readonly AnalysisOptions _options;
        private readonly IWebHostEnvironment _env;
        private readonly ICurrentUser _user;

        public ModelImportService(
            AppDbContext db,
            IOptions<AnalysisOptions> options,
            IWebHostEnvironment env,
            ICurrentUser user)
        {
            _db = db;
            _options = options.Value;
            _env = env;
            _user = user;
        }

        public async Task<ModelImportResult> ImportAsync(
            IFormFile zipFile,
            string modelName,
            string? fieldName,
            string? groupName,
            DateTime? asOfDate,
            string? comment,
            CancellationToken cancellationToken = default)
        {
            if (zipFile == null || zipFile.Length == 0)
                return Fail("Файл не выбран.");

            if (string.IsNullOrWhiteSpace(modelName))
                return Fail("Укажите наименование модели.");

            var extractPath = Path.Combine(Path.GetTempPath(), "GTM_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(extractPath);

            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var zipPath = Path.Combine(extractPath, "archive.zip");
                await using (var stream = new FileStream(zipPath, FileMode.Create))
                    await zipFile.CopyToAsync(stream, cancellationToken);

                ZipFile.ExtractToDirectory(zipPath, extractPath);

                var files = Directory.GetFiles(extractPath, "*.csv", SearchOption.AllDirectories);
                if (files.Length == 0)
                    return Fail("В архиве нет CSV-файлов.");

                var resolvedDate = DateTime.SpecifyKind((asOfDate ?? DateTime.UtcNow).Date, DateTimeKind.Utc);
                var createdBy = _user.IsAuthenticated ? _user.DisplayName : "Администратор";
                var model = new GtmModel
                {
                    Name = modelName.Trim(),
                    FieldName = NullIfEmpty(fieldName),
                    GroupName = NullIfEmpty(groupName),
                    Status = "Loaded",
                    AsOfDate = resolvedDate,
                    Comment = NullIfEmpty(comment),
                    Software = "GTM",
                    Version = "1.0",
                    CreatedBy = createdBy,
                    CreatedAt = DateTime.UtcNow
                };

                _db.GtmModels.Add(model);
                await _db.SaveChangesAsync(cancellationToken);

                var storageRoot = Path.Combine(_env.ContentRootPath, _options.StorageRoot, model.Id.ToString());
                Directory.CreateDirectory(storageRoot);
                var archiveRel = Path.Combine(_options.StorageRoot, model.Id.ToString(), "source.zip").Replace('\\', '/');
                var archiveAbs = Path.Combine(_env.ContentRootPath, archiveRel);
                File.Copy(zipPath, archiveAbs, true);
                model.ArchivePath = archiveRel;

                foreach (var path in files)
                {
                    var info = new FileInfo(path);
                    var destName = info.Name;
                    var destAbs = Path.Combine(storageRoot, destName);
                    File.Copy(path, destAbs, true);
                    var rel = Path.Combine(_options.StorageRoot, model.Id.ToString(), destName).Replace('\\', '/');
                    model.Files.Add(new ModelFile
                    {
                        Name = Path.GetFileNameWithoutExtension(info.Name),
                        Extension = info.Extension,
                        Category = Categorize(info.Name),
                        SizeBytes = info.Length,
                        StoragePath = rel
                    });
                }

                await _db.SaveChangesAsync(cancellationToken);

                await ImportPlastsAsync(Find(files, "plasts.csv"), model.Id, cancellationToken);
                await ImportWellsAsync(Find(files, "wells_topology.csv"), model.Id, cancellationToken);
                await ImportHistoryAsync(Find(files, "history.csv"), model.Id, cancellationToken);
                await ImportPvtAsync(Find(files, "pvt.csv"), model.Id, cancellationToken);

                if (asOfDate == null)
                {
                    var historyMax = await MaxHistoryDateAsync(model.Id, cancellationToken);
                    if (historyMax.HasValue)
                    {
                        model.AsOfDate = historyMax.Value;
                        await _db.SaveChangesAsync(cancellationToken);
                    }
                }

                await transaction.CommitAsync(cancellationToken);
                return new ModelImportResult
                {
                    Success = true,
                    Message = $"Модель «{model.Name}» загружена.",
                    ModelId = model.Id
                };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                var details = ex.InnerException?.Message;
                return Fail(string.IsNullOrWhiteSpace(details) ? ex.Message : $"{ex.Message} | {details}");
            }
            finally
            {
                if (Directory.Exists(extractPath))
                    Directory.Delete(extractPath, true);
            }
        }

        public string? ResolveAbsolutePath(string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return null;
            var full = Path.GetFullPath(Path.Combine(_env.ContentRootPath, relativePath));
            var root = Path.GetFullPath(_env.ContentRootPath);
            return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? full : null;
        }

        private async Task ImportWellsAsync(string? path, int modelId, CancellationToken cancellationToken)
        {
            if (path == null)
                return;

            using var reader = new StreamReader(path);
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = DetectDelimiter(path),
                TrimOptions = TrimOptions.Trim
            };
            using var csv = new CsvReader(reader, config);
            var records = csv.GetRecords<WellCsvRow>().ToList();
            var plastIds = await _db.Plasts
                .Where(plast => plast.ModelId == modelId)
                .Select(plast => plast.Id)
                .ToListAsync(cancellationToken);
            var plastSet = plastIds.ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var rec in records)
            {
                if (string.IsNullOrWhiteSpace(rec.ID))
                    continue;
                if (_db.Wells.Any(well => well.ModelId == modelId && well.Id == rec.ID))
                    continue;

                var plastId = string.IsNullOrWhiteSpace(rec.PlastID) ? null : rec.PlastID.Trim();
                if (plastId != null && !plastSet.Contains(plastId))
                    plastId = null;

                var isInj = rec.WellType.Contains("Inj", StringComparison.OrdinalIgnoreCase)
                            || rec.WellType.Equals("INJ", StringComparison.OrdinalIgnoreCase);

                _db.Wells.Add(new Well
                {
                    Id = rec.ID.Trim(),
                    ModelId = modelId,
                    Name = rec.Name,
                    WellType = rec.WellType,
                    Status = rec.Status,
                    FundStatus = isInj ? WellFundStatuses.InjectionPpd : WellFundStatuses.Active,
                    CalendarDays = 30,
                    DowntimeDays = 0,
                    CoordinateX = rec.CoordX,
                    CoordinateY = rec.CoordY,
                    PlastId = plastId
                });
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        private async Task ImportPlastsAsync(string? path, int modelId, CancellationToken cancellationToken)
        {
            if (path == null)
                return;

            using var reader = new StreamReader(path);
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = DetectDelimiter(path),
                TrimOptions = TrimOptions.Trim
            };
            using var csv = new CsvReader(reader, config);
            var records = csv.GetRecords<PlastCsvRow>().ToList();

            foreach (var rec in records)
            {
                if (string.IsNullOrWhiteSpace(rec.PlastID))
                    continue;
                if (_db.Plasts.Any(plast => plast.ModelId == modelId && plast.Id == rec.PlastID))
                    continue;

                _db.Plasts.Add(new Plast
                {
                    Id = rec.PlastID.Trim(),
                    ModelId = modelId,
                    Name = rec.Name,
                    FluidType = string.IsNullOrWhiteSpace(rec.FluidType) ? "Oil" : rec.FluidType,
                    InitialPressure = rec.InitialPressure,
                    CurrentPressure = rec.CurrentPressure,
                    Porosity = rec.Porosity,
                    Permeability = rec.Permeability,
                    Area = rec.Area,
                    Thickness = rec.Thickness,
                    OilSaturation = rec.OilSaturation,
                    GasSaturation = rec.GasSaturation,
                    InitialOilReserves = rec.InitialOilReserves,
                    InitialGasReserves = rec.InitialGasReserves,
                    RemainingOilReserves = rec.InitialOilReserves,
                    RemainingGasReserves = rec.InitialGasReserves,
                    AreaSource = rec.Area > 0 ? DataProvenance.Import : DataProvenance.Assumption,
                    ThicknessSource = rec.Thickness > 0 ? DataProvenance.Import : DataProvenance.Assumption,
                    PorositySource = rec.Porosity > 0 ? DataProvenance.Import : DataProvenance.Assumption,
                    PermeabilitySource = rec.Permeability > 0 ? DataProvenance.Import : DataProvenance.Assumption,
                    PressureSource = rec.InitialPressure > 0 ? DataProvenance.Import : DataProvenance.Assumption,
                    ReservesSource = rec.InitialOilReserves > 0 || rec.InitialGasReserves > 0
                        ? DataProvenance.Import
                        : DataProvenance.Assumption
                });
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        private async Task ImportHistoryAsync(string? path, int modelId, CancellationToken cancellationToken)
        {
            if (path == null)
                return;

            using var reader = new StreamReader(path);
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = DetectDelimiter(path),
                TrimOptions = TrimOptions.Trim
            };
            using var csv = new CsvReader(reader, config);
            var records = csv.GetRecords<HistoryCsvRow>().ToList();
            var wellIds = (await _db.Wells
                    .Where(well => well.ModelId == modelId)
                    .Select(well => well.Id)
                    .ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var rec in records)
            {
                if (!wellIds.Contains(rec.WellID))
                    continue;

                _db.Measurements.Add(new Measurement
                {
                    Date = DateTime.SpecifyKind(rec.Date, DateTimeKind.Utc),
                    ModelId = modelId,
                    WellId = rec.WellID,
                    OilRate = rec.Q_oil,
                    LiquidRate = rec.Q_liquid,
                    GasRate = rec.Q_gas,
                    WaterRate = rec.Q_water,
                    BHP = rec.P_bhp,
                    WHP = rec.P_whp,
                    Temperature = rec.Temperature
                });
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        private async Task ImportPvtAsync(string? path, int modelId, CancellationToken cancellationToken)
        {
            if (path == null)
                return;

            using var reader = new StreamReader(path);
            var header = (await reader.ReadLineAsync(cancellationToken)) ?? string.Empty;
            var delim = header.Count(ch => ch == ';') > header.Count(ch => ch == ',') ? ';' : ',';
            var cols = header.Split(delim).Select(item => item.Trim().ToLowerInvariant()).ToArray();
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line == null)
                return;

            var values = line.Split(delim);
            double Read(params string[] names)
            {
                for (var i = 0; i < cols.Length && i < values.Length; i++)
                {
                    if (names.Any(name => cols[i].Contains(name, StringComparison.OrdinalIgnoreCase)))
                    {
                        if (double.TryParse(values[i].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                            return number;
                    }
                }

                return 0;
            }

            var oilDensity = Read("oil_density", "rho_oil", "density_oil", "ρн", "ro_oil");
            var gasDensity = Read("gas_density", "rho_gas", "density_gas");
            var bo = Read("bo", "oil_fvf");
            var bg = Read("bg", "gas_fvf");
            var rs = Read("rs", "gor", "solution");

            _db.PvtProperties.Add(new PvtProperty
            {
                ModelId = modelId,
                OilDensity = oilDensity > 0 ? oilDensity : 0.85,
                GasDensity = gasDensity > 0 ? gasDensity : 0.75,
                Bo = bo > 0 ? bo : 1.2,
                Bg = bg > 0 ? bg : 0.005,
                Rs = rs > 0 ? rs : 80,
                SourceFile = Path.GetFileName(path),
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(cancellationToken);
        }

        private async Task<DateTime?> MaxHistoryDateAsync(int modelId, CancellationToken cancellationToken)
        {
            var max = await _db.Measurements
                .Where(item => item.ModelId == modelId)
                .MaxAsync(item => (DateTime?)item.Date, cancellationToken);
            return max.HasValue ? DateTime.SpecifyKind(max.Value.Date, DateTimeKind.Utc) : null;
        }

        private static string DetectDelimiter(string path)
        {
            var header = File.ReadLines(path).FirstOrDefault() ?? string.Empty;
            return header.Count(ch => ch == ';') > header.Count(ch => ch == ',') ? ";" : ",";
        }

        private static string? Find(IEnumerable<string> files, string name) =>
            files.FirstOrDefault(path => string.Equals(Path.GetFileName(path), name, StringComparison.OrdinalIgnoreCase));

        private static string Categorize(string fileName)
        {
            var name = fileName.ToLowerInvariant();
            if (name.Contains("pvt")) return "PVT";
            if (name.Contains("well")) return "Скважины";
            if (name.Contains("plast")) return "Пласты";
            if (name.Contains("history")) return "История";
            return "Прочее";
        }

        private static string? NullIfEmpty(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static ModelImportResult Fail(string message) => new()
        {
            Success = false,
            Message = message
        };
    }
}
using GTM.Data;
using GTM.Models;
using GTM.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace GTM.Services
{
    public interface IPlastHistoryService
    {
        Task EnsureHistoryAsync(int modelId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<WellOption>> GetPlastOptionsAsync(int modelId, CancellationToken cancellationToken = default);
        Task<(DateTime? From, DateTime? To)> GetSpanAsync(int modelId, string plastId, CancellationToken cancellationToken = default);
        Task<RetrospectiveAnalysisResult> AnalyzeAsync(int modelId, string plastId, DateTime periodFrom, DateTime periodTo, CancellationToken cancellationToken = default);
        Task<PlastLifeEstimate?> EstimateLifeAsync(int modelId, string plastId, DateTime asOfDate, CancellationToken cancellationToken = default);
        Task<Plast?> GetPlastAsync(int modelId, string plastId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PlastMeasurement>> GetMeasurementsAsync(int modelId, string? plastId, CancellationToken cancellationToken = default);
    }

    public sealed class PlastHistoryService : IPlastHistoryService
    {
        private readonly AppDbContext _db;

        public PlastHistoryService(AppDbContext db)
        {
            _db = db;
        }

        public async Task EnsureHistoryAsync(int modelId, CancellationToken cancellationToken = default)
        {
            var plasts = await _db.Plasts.Where(plast => plast.ModelId == modelId).ToListAsync(cancellationToken);
            if (plasts.Count == 0)
                return;

            await AssignWellsAsync(modelId, plasts, cancellationToken);

            var wells = await _db.Wells.AsNoTracking()
                .Include(well => well.Measurements)
                .Where(well => well.ModelId == modelId)
                .ToListAsync(cancellationToken);

            var existing = await _db.PlastMeasurements.AsNoTracking()
                .Where(item => item.ModelId == modelId)
                .Select(item => item.PlastId)
                .Distinct()
                .ToListAsync(cancellationToken);
            var existingSet = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var plast in plasts)
            {
                if (existingSet.Contains(plast.Id))
                    continue;

                var plastWells = wells.Where(well => well.PlastId == plast.Id).ToList();
                var series = BuildSeries(plast, plastWells);
                if (series.Count == 0)
                    continue;

                _db.PlastMeasurements.AddRange(series);
                existingSet.Add(plast.Id);
                var last = series[^1];
                plast.RemainingOilReserves = last.RemainingOil;
                plast.RemainingGasReserves = last.RemainingGas;
                plast.CurrentPressure = last.ReservoirPressure;
                if (plast.InitialOilReserves <= 0)
                    plast.InitialOilReserves = Round(last.CumulativeOil + last.RemainingOil);
                if (plast.InitialGasReserves <= 0)
                    plast.InitialGasReserves = Round(last.CumulativeGas + last.RemainingGas);
            }

            await _db.SaveChangesAsync(cancellationToken);
            await RefreshReservesSnapshotAsync(modelId, plasts, cancellationToken);
        }

        public async Task<IReadOnlyList<WellOption>> GetPlastOptionsAsync(int modelId, CancellationToken cancellationToken = default)
        {
            await EnsureHistoryAsync(modelId, cancellationToken);
            return await _db.Plasts.AsNoTracking()
                .Where(plast => plast.ModelId == modelId)
                .OrderBy(plast => plast.Id)
                .Select(plast => new WellOption
                {
                    Id = plast.Id,
                    Title = string.IsNullOrWhiteSpace(plast.Name) || plast.Name == plast.Id
                        ? plast.Id
                        : $"{plast.Name} ({plast.Id})"
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<(DateTime? From, DateTime? To)> GetSpanAsync(int modelId, string plastId, CancellationToken cancellationToken = default)
        {
            await EnsureHistoryAsync(modelId, cancellationToken);
            var dates = await _db.PlastMeasurements.AsNoTracking()
                .Where(item => item.ModelId == modelId && item.PlastId == plastId)
                .Select(item => item.Date)
                .ToListAsync(cancellationToken);
            if (dates.Count == 0)
                return (null, null);
            return (dates.Min().Date, dates.Max().Date);
        }

        public async Task<RetrospectiveAnalysisResult> AnalyzeAsync(
            int modelId,
            string plastId,
            DateTime periodFrom,
            DateTime periodTo,
            CancellationToken cancellationToken = default)
        {
            await EnsureHistoryAsync(modelId, cancellationToken);
            if (string.IsNullOrWhiteSpace(plastId))
                return RetrospectiveAnalysisResult.Fail("Выберите пласт.");

            var plast = await _db.Plasts.AsNoTracking()
                .FirstOrDefaultAsync(item => item.ModelId == modelId && item.Id == plastId, cancellationToken);
            if (plast == null)
                return RetrospectiveAnalysisResult.Fail("Пласт не найден.");

            var (_, _, asOfDay) = RetrospectiveCalculator.CreateWindow(periodFrom, periodTo);
            var windowStart = DateTime.SpecifyKind(periodFrom.Date, DateTimeKind.Utc);

            var facts = await _db.PlastMeasurements.AsNoTracking()
                .Where(item => item.ModelId == modelId
                               && item.PlastId == plastId
                               && item.Date >= windowStart
                               && item.Date <= asOfDay.AddDays(1).AddTicks(-1))
                .OrderBy(item => item.Date)
                .ToListAsync(cancellationToken);

            var days = facts.Select(ToParameterDay).ToList();
            var title = string.IsNullOrWhiteSpace(plast.Name) ? plast.Id : plast.Name;
            return RetrospectiveCalculator.CalculateFromFacts(
                plast.Id,
                title,
                asOfDay,
                windowStart,
                PlastParameters.All,
                days.Select(day => new FactDay
                {
                    Date = day.Date,
                    Values = PlastParameters.All.ToDictionary(item => item.Key, item => day.Get(item.Key))
                }).ToList());
        }

        public async Task<PlastLifeEstimate?> EstimateLifeAsync(
            int modelId,
            string plastId,
            DateTime asOfDate,
            CancellationToken cancellationToken = default)
        {
            await EnsureHistoryAsync(modelId, cancellationToken);
            var asOf = DateTime.SpecifyKind(asOfDate.Date, DateTimeKind.Utc);
            var point = await _db.PlastMeasurements.AsNoTracking()
                .Where(item => item.ModelId == modelId && item.PlastId == plastId && item.Date <= asOf.AddDays(1).AddTicks(-1))
                .OrderByDescending(item => item.Date)
                .FirstOrDefaultAsync(cancellationToken);
            if (point == null)
                return null;

            double? oilLife = point.DailyOilRate > 0.01
                ? Math.Round(point.RemainingOil * 1000d / point.DailyOilRate, 0)
                : null;
            double? gasLife = point.DailyGasRate > 0.01
                ? Math.Round(point.RemainingGas * 1000d / point.DailyGasRate, 0)
                : null;

            var parts = new List<string>
            {
                $"На {point.Date:dd.MM.yyyy}: Pпл = {point.ReservoirPressure:0.00} атм, КИН = {point.RecoveryFactorOil:0.0} %, КИГ = {point.RecoveryFactorGas:0.0} %."
            };
            parts.Add($"Остаток нефти {point.RemainingOil:0.00} тыс. т, газа {point.RemainingGas:0.00} млн м³.");
            if (oilLife.HasValue)
                parts.Add($"При текущем отборе нефти (~{point.DailyOilRate:0.00} т/сут) запасов хватит примерно на {oilLife:0} сут (~{oilLife / 365.0:0.0} лет).");
            else
                parts.Add("Текущий отбор нефти близок к нулю — оценка срока истощения по нефти не выполняется.");
            if (gasLife.HasValue)
                parts.Add($"По газу при ~{point.DailyGasRate:0.00} тыс. м³/сут — около {gasLife:0} сут (~{gasLife / 365.0:0.0} лет).");

            return new PlastLifeEstimate
            {
                RemainingOil = point.RemainingOil,
                RemainingGas = point.RemainingGas,
                DailyOilRate = point.DailyOilRate,
                DailyGasRate = point.DailyGasRate,
                OilLifeDays = oilLife,
                GasLifeDays = gasLife,
                RecoveryFactorOil = point.RecoveryFactorOil,
                RecoveryFactorGas = point.RecoveryFactorGas,
                ReservoirPressure = point.ReservoirPressure,
                Summary = string.Join(" ", parts)
            };
        }

        public Task<Plast?> GetPlastAsync(int modelId, string plastId, CancellationToken cancellationToken = default) =>
            _db.Plasts.AsNoTracking().FirstOrDefaultAsync(item => item.ModelId == modelId && item.Id == plastId, cancellationToken);

        public async Task<IReadOnlyList<PlastMeasurement>> GetMeasurementsAsync(
            int modelId,
            string? plastId,
            CancellationToken cancellationToken = default)
        {
            await EnsureHistoryAsync(modelId, cancellationToken);
            var query = _db.PlastMeasurements.AsNoTracking().Where(item => item.ModelId == modelId);
            if (!string.IsNullOrWhiteSpace(plastId))
                query = query.Where(item => item.PlastId == plastId);
            return await query.OrderBy(item => item.PlastId).ThenBy(item => item.Date).ToListAsync(cancellationToken);
        }

        private async Task AssignWellsAsync(int modelId, IReadOnlyList<Plast> plasts, CancellationToken cancellationToken)
        {
            var wells = await _db.Wells
                .Where(well => well.ModelId == modelId && (well.PlastId == null || well.PlastId == string.Empty))
                .ToListAsync(cancellationToken);
            if (wells.Count == 0 || plasts.Count == 0)
                return;

            for (var i = 0; i < wells.Count; i++)
                wells[i].PlastId = plasts[i % plasts.Count].Id;

            await _db.SaveChangesAsync(cancellationToken);
        }

        private async Task RefreshReservesSnapshotAsync(int modelId, IReadOnlyList<Plast> plasts, CancellationToken cancellationToken)
        {
            var changed = false;
            foreach (var plast in plasts)
            {
                if (plast.InitialOilReserves > 0 && plast.RemainingOilReserves > 0)
                    continue;

                var last = await _db.PlastMeasurements.AsNoTracking()
                    .Where(item => item.ModelId == modelId && item.PlastId == plast.Id)
                    .OrderByDescending(item => item.Date)
                    .FirstOrDefaultAsync(cancellationToken);
                if (last == null)
                    continue;

                if (plast.InitialOilReserves <= 0)
                    plast.InitialOilReserves = Round(last.CumulativeOil + last.RemainingOil);
                if (plast.InitialGasReserves <= 0)
                    plast.InitialGasReserves = Round(last.CumulativeGas + last.RemainingGas);
                plast.RemainingOilReserves = last.RemainingOil;
                plast.RemainingGasReserves = last.RemainingGas;
                plast.CurrentPressure = last.ReservoirPressure;
                changed = true;
            }

            if (changed)
                await _db.SaveChangesAsync(cancellationToken);
        }

        private static List<PlastMeasurement> BuildSeries(Plast plast, IReadOnlyList<Well> wells)
        {
            var byDate = wells
                .SelectMany(well => well.Measurements)
                .GroupBy(item => item.Date.Date)
                .OrderBy(group => group.Key)
                .ToList();

            if (byDate.Count == 0)
                return new List<PlastMeasurement>();

            var totalOilT = byDate.Sum(group => group.Sum(item => item.OilRate));
            var totalGas = byDate.Sum(group => group.Sum(item => item.GasRate));
            var avgOil = byDate.Average(group => group.Sum(item => item.OilRate));
            var avgGas = byDate.Average(group => group.Sum(item => item.GasRate));

            var reservesWereEmpty = plast.InitialOilReserves <= 0 && plast.InitialGasReserves <= 0;
            var initialOil = plast.InitialOilReserves > 0
                ? plast.InitialOilReserves
                : Round(Math.Max(totalOilT / 1000d * 2.8, totalOilT / 1000d + avgOil * 365 * 4 / 1000d));
            var initialGas = plast.InitialGasReserves > 0
                ? plast.InitialGasReserves
                : Round(Math.Max(totalGas / 1000d * 2.8, totalGas / 1000d + avgGas * 365 * 4 / 1000d));

            if (plast.Area <= 0)
            {
                plast.Area = 250;
                plast.AreaSource = DataProvenance.Assumption;
            }
            if (plast.Thickness <= 0)
            {
                plast.Thickness = 12;
                plast.ThicknessSource = DataProvenance.Assumption;
            }
            if (plast.OilSaturation <= 0)
                plast.OilSaturation = plast.FluidType.Equals("Gas", StringComparison.OrdinalIgnoreCase) ? 0.15 : 0.65;
            if (plast.GasSaturation <= 0)
                plast.GasSaturation = plast.FluidType.Equals("Gas", StringComparison.OrdinalIgnoreCase) ? 0.7 : 0.12;
            if (plast.Porosity <= 0)
            {
                plast.Porosity = 0.18;
                plast.PorositySource = DataProvenance.Assumption;
            }
            if (plast.Permeability <= 0)
            {
                plast.Permeability = 45;
                plast.PermeabilitySource = DataProvenance.Assumption;
            }
            if (plast.InitialPressure <= 0)
            {
                plast.InitialPressure = 180;
                plast.PressureSource = DataProvenance.Assumption;
            }
            if (plast.CurrentPressure <= 0)
                plast.CurrentPressure = Math.Max(40, plast.InitialPressure * 0.7);

            plast.InitialOilReserves = initialOil;
            plast.InitialGasReserves = initialGas;
            if (reservesWereEmpty)
                plast.ReservesSource = DataProvenance.Calculated;

            var p0 = plast.InitialPressure;
            var pMin = Math.Min(plast.CurrentPressure, p0 * 0.55);
            var cumOil = 0d;
            var cumGas = 0d;
            var series = new List<PlastMeasurement>();

            foreach (var group in byDate)
            {
                var oilRate = group.Sum(item => item.OilRate);
                var gasRate = group.Sum(item => item.GasRate);
                var liquid = group.Sum(item => item.LiquidRate);
                var water = group.Sum(item => item.WaterRate);
                var waterCut = liquid > 0 ? 100d * water / liquid : 0;
                var avgBhp = group.Average(item => item.BHP);

                cumOil += oilRate / 1000d;
                cumGas += gasRate / 1000d;
                var remainOil = Math.Max(0, Round(initialOil - cumOil));
                var remainGas = Math.Max(0, Round(initialGas - cumGas));
                var rfOil = initialOil <= 0 ? 0 : Round(100d * cumOil / initialOil);
                var rfGas = initialGas <= 0 ? 0 : Round(100d * cumGas / initialGas);
                var deplete = Math.Clamp(Math.Max(rfOil, rfGas) / 100d, 0, 1);
                var pressure = avgBhp > 1
                    ? Round(0.55 * avgBhp + 0.45 * (p0 - (p0 - pMin) * deplete))
                    : Round(p0 - (p0 - pMin) * deplete);

                series.Add(new PlastMeasurement
                {
                    Date = DateTime.SpecifyKind(group.Key, DateTimeKind.Utc),
                    ModelId = plast.ModelId,
                    PlastId = plast.Id,
                    ReservoirPressure = pressure,
                    Porosity = Round(plast.Porosity),
                    Permeability = Round(plast.Permeability),
                    RemainingOil = remainOil,
                    RemainingGas = remainGas,
                    CumulativeOil = Round(cumOil),
                    CumulativeGas = Round(cumGas),
                    RecoveryFactorOil = rfOil,
                    RecoveryFactorGas = rfGas,
                    DailyOilRate = Round(oilRate),
                    DailyGasRate = Round(gasRate),
                    WaterCut = Round(waterCut)
                });
            }

            return series;
        }

        private static PlastParameterDay ToParameterDay(PlastMeasurement item) => new()
        {
            Date = item.Date,
            ReservoirPressure = item.ReservoirPressure,
            RemainingOil = item.RemainingOil,
            RemainingGas = item.RemainingGas,
            RecoveryFactorOil = item.RecoveryFactorOil,
            RecoveryFactorGas = item.RecoveryFactorGas,
            DailyOilRate = item.DailyOilRate,
            DailyGasRate = item.DailyGasRate,
            WaterCut = item.WaterCut,
            Porosity = item.Porosity,
            Permeability = item.Permeability
        };

        private static double Round(double value) =>
            Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}

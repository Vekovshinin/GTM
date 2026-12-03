using GTM.Data;
using GTM.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace GTM.Services
{
    public interface IRetrospectiveAnalysisService
    {
        Task<IReadOnlyList<WellOption>> GetWellsAsync(int modelId, CancellationToken cancellationToken = default);

        Task<DateTime?> GetLatestMeasurementDateAsync(int modelId, string? wellId, CancellationToken cancellationToken = default);

        Task<(DateTime? From, DateTime? To)> GetMeasurementSpanAsync(int modelId, string? wellId, CancellationToken cancellationToken = default);

        Task<RetrospectiveAnalysisResult> AnalyzeAsync(int modelId, string wellId, DateTime asOfDate, CancellationToken cancellationToken = default);

        Task<RetrospectiveAnalysisResult> AnalyzeAsync(int modelId, string wellId, DateTime periodFrom, DateTime periodTo, CancellationToken cancellationToken = default);
    }

    public class RetrospectiveAnalysisService : IRetrospectiveAnalysisService
    {
        private readonly AppDbContext _db;

        public RetrospectiveAnalysisService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<IReadOnlyList<WellOption>> GetWellsAsync(int modelId, CancellationToken cancellationToken = default)
        {
            var wells = await _db.Wells
                .AsNoTracking()
                .Where(well => well.ModelId == modelId && well.Measurements.Any(measurement => measurement.OilRate > 0))
                .OrderBy(well => well.Id)
                .Select(well => new { well.Id, well.Name })
                .ToListAsync(cancellationToken);

            return wells
                .Select(well => new WellOption
                {
                    Id = well.Id,
                    Title = FormatTitle(well.Id, well.Name)
                })
                .ToList();
        }

        public async Task<(DateTime? From, DateTime? To)> GetMeasurementSpanAsync(int modelId, string? wellId, CancellationToken cancellationToken = default)
        {
            var query = _db.Measurements.AsNoTracking().Where(measurement => measurement.ModelId == modelId);
            if (!string.IsNullOrWhiteSpace(wellId))
                query = query.Where(measurement => measurement.WellId == wellId);

            var from = await query.MinAsync(measurement => (DateTime?)measurement.Date, cancellationToken);
            var to = await query.MaxAsync(measurement => (DateTime?)measurement.Date, cancellationToken);
            return (DateOnly(from), DateOnly(to));
        }

        public async Task<DateTime?> GetLatestMeasurementDateAsync(int modelId, string? wellId, CancellationToken cancellationToken = default)
        {
            var date = await MaxDateAsync(modelId, wellId, cancellationToken);
            if (date == null && !string.IsNullOrWhiteSpace(wellId))
                date = await MaxDateAsync(modelId, null, cancellationToken);

            return date;
        }

        public Task<RetrospectiveAnalysisResult> AnalyzeAsync(
            int modelId,
            string wellId,
            DateTime asOfDate,
            CancellationToken cancellationToken = default)
        {
            var window = RetrospectiveCalculator.CreateWindow(asOfDate);
            return AnalyzeAsync(modelId, wellId, window.WindowStart, window.AsOfDay, cancellationToken);
        }

        public async Task<RetrospectiveAnalysisResult> AnalyzeAsync(
            int modelId,
            string wellId,
            DateTime periodFrom,
            DateTime periodTo,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(wellId))
                return RetrospectiveAnalysisResult.Fail("Выберите скважину.");

            wellId = wellId.Trim();
            var window = RetrospectiveCalculator.CreateWindow(periodFrom, periodTo);

            var well = await _db.Wells
                .AsNoTracking()
                .Where(item => item.ModelId == modelId && item.Id == wellId)
                .Select(item => new { item.Id, item.Name })
                .FirstOrDefaultAsync(cancellationToken);

            if (well == null)
                return RetrospectiveAnalysisResult.Fail("Скважина не найдена.");

            var factRows = await _db.Measurements
                .AsNoTracking()
                .Where(measurement =>
                    measurement.ModelId == modelId &&
                    measurement.WellId == wellId &&
                    measurement.Date >= window.WindowStart &&
                    measurement.Date < window.WindowEndExclusive)
                .Select(measurement => new
                {
                    measurement.Date,
                    measurement.OilRate,
                    measurement.LiquidRate,
                    measurement.GasRate,
                    measurement.WaterRate,
                    measurement.BHP,
                    measurement.WHP,
                    measurement.Temperature
                })
                .ToListAsync(cancellationToken);

            var parameterDays = factRows
                .GroupBy(row => row.Date.Date)
                .Select(group => new ParameterDay
                {
                    Date = DateTime.SpecifyKind(group.Key, DateTimeKind.Utc),
                    OilRate = Round(group.Average(item => item.OilRate)),
                    LiquidRate = Round(group.Average(item => item.LiquidRate)),
                    GasRate = Round(group.Average(item => item.GasRate)),
                    WaterRate = Round(group.Average(item => item.WaterRate)),
                    BHP = Round(group.Average(item => item.BHP)),
                    WHP = Round(group.Average(item => item.WHP)),
                    Temperature = Round(group.Average(item => item.Temperature))
                })
                .OrderBy(day => day.Date)
                .ToList();

            return RetrospectiveCalculator.Calculate(
                well.Id,
                well.Name,
                window.AsOfDay,
                window.WindowStart,
                parameterDays);
        }

        private async Task<DateTime?> MaxDateAsync(int modelId, string? wellId, CancellationToken cancellationToken)
        {
            var query = _db.Measurements.AsNoTracking().Where(measurement => measurement.ModelId == modelId);
            if (!string.IsNullOrWhiteSpace(wellId))
                query = query.Where(measurement => measurement.WellId == wellId);

            var max = await query.MaxAsync(measurement => (DateTime?)measurement.Date, cancellationToken);
            return DateOnly(max);
        }

        private static DateTime? DateOnly(DateTime? value) =>
            value.HasValue ? DateTime.SpecifyKind(value.Value.Date, DateTimeKind.Utc) : null;

        private static double Round(double value) =>
            Math.Round(value, RetrospectiveCalculator.RateDecimals, MidpointRounding.AwayFromZero);

        private static string FormatTitle(string id, string name)
        {
            if (string.IsNullOrWhiteSpace(name) || string.Equals(name, id, StringComparison.Ordinal))
                return id;

            return $"{name} ({id})";
        }
    }
}

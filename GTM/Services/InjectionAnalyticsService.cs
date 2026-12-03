using GTM.Data;
using Microsoft.EntityFrameworkCore;

namespace GTM.Services
{
    public sealed class InjectionAnalytics
    {
        public double InjectionTotal { get; init; }
        public double LiquidProductionTotal { get; init; }
        public double OilProductionTotal { get; init; }
        public double AverageWaterCutPercent { get; init; }
        public double VoidageReplacementRatio { get; init; }
        public IReadOnlyList<WellWaterCutRow> Wells { get; init; } = Array.Empty<WellWaterCutRow>();
    }

    public sealed class WellWaterCutRow
    {
        public string WellId { get; init; } = string.Empty;
        public string WellName { get; init; } = string.Empty;
        public string WellType { get; init; } = string.Empty;
        public double WaterCutPercent { get; init; }
        public double OilRate { get; init; }
        public double LiquidRate { get; init; }
        public double WaterOrInjectionRate { get; init; }
    }

    public interface IInjectionAnalyticsService
    {
        Task<InjectionAnalytics> AnalyzeAsync(int modelId, CancellationToken cancellationToken = default);
    }

    public sealed class InjectionAnalyticsService : IInjectionAnalyticsService
    {
        private readonly AppDbContext _db;

        public InjectionAnalyticsService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<InjectionAnalytics> AnalyzeAsync(int modelId, CancellationToken cancellationToken = default)
        {
            var wells = await _db.Wells.AsNoTracking()
                .Where(well => well.ModelId == modelId)
                .ToListAsync(cancellationToken);
            var measurements = await _db.Measurements.AsNoTracking()
                .Where(item => item.ModelId == modelId)
                .ToListAsync(cancellationToken);

            var rows = new List<WellWaterCutRow>();
            double inj = 0, liq = 0, oil = 0, waterProd = 0;

            foreach (var well in wells)
            {
                var series = measurements.Where(item => item.WellId == well.Id).ToList();
                if (series.Count == 0)
                    continue;

                var recent = series.OrderByDescending(item => item.Date).Take(7).ToList();
                var oilRate = recent.Average(item => item.OilRate);
                var liquidRate = recent.Average(item => item.LiquidRate);
                var waterRate = recent.Average(item => item.WaterRate);
                var isInj = well.WellType.Contains("Inj", StringComparison.OrdinalIgnoreCase)
                            || well.WellType.Equals("INJ", StringComparison.OrdinalIgnoreCase)
                            || well.FundStatus == Models.WellFundStatuses.InjectionPpd;

                if (isInj)
                    inj += waterRate;
                else
                {
                    liq += liquidRate;
                    oil += oilRate;
                    waterProd += waterRate;
                }

                rows.Add(new WellWaterCutRow
                {
                    WellId = well.Id,
                    WellName = well.Name,
                    WellType = well.WellType,
                    OilRate = Math.Round(oilRate, 2),
                    LiquidRate = Math.Round(liquidRate, 2),
                    WaterOrInjectionRate = Math.Round(waterRate, 2),
                    WaterCutPercent = liquidRate <= 0 ? 0 : Math.Round(100d * waterRate / liquidRate, 1)
                });
            }

            return new InjectionAnalytics
            {
                InjectionTotal = Math.Round(inj, 2),
                LiquidProductionTotal = Math.Round(liq, 2),
                OilProductionTotal = Math.Round(oil, 2),
                AverageWaterCutPercent = liq <= 0 ? 0 : Math.Round(100d * waterProd / liq, 1),
                VoidageReplacementRatio = liq <= 0 ? 0 : Math.Round(inj / liq, 2),
                Wells = rows.OrderByDescending(item => item.WaterCutPercent).ToList()
            };
        }
    }
}
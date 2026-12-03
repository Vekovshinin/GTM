using GTM.Data;
using GTM.Models;
using GTM.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GTM.Services
{
    public sealed class GtmCandidate
    {
        public string WellId { get; init; } = string.Empty;
        public string WellName { get; init; } = string.Empty;
        public string? PlastId { get; init; }
        public string PlastName { get; set; } = string.Empty;
        public string WellType { get; init; } = string.Empty;
        public bool IsGas { get; init; }
        public double LastOilRate { get; init; }
        public double LastGasRate { get; init; }
        public double LastWaterCut { get; init; }
        public string FundStatus { get; init; } = string.Empty;
        public double OilDeclinePercent { get; init; }
        public double WaterCutRisePercent { get; init; }
        public double Score { get; init; }
        public string Reason { get; init; } = string.Empty;
        public string SuggestedType { get; set; } = GtmInterventionTypes.Opz;
        public double SuggestedGain { get; set; }
        public int EffectDays { get; set; } = 180;
        public string SuggestionNote { get; set; } = string.Empty;
    }

    public interface IGtmCandidateService
    {
        Task<IReadOnlyList<GtmCandidate>> RankAsync(int modelId, CancellationToken cancellationToken = default);
    }

    public sealed class GtmCandidateService : IGtmCandidateService
    {
        private readonly AppDbContext _db;
        private readonly AnalysisOptions _options;

        public GtmCandidateService(AppDbContext db, IOptions<AnalysisOptions> options)
        {
            _db = db;
            _options = options.Value;
        }

        public async Task<IReadOnlyList<GtmCandidate>> RankAsync(int modelId, CancellationToken cancellationToken = default)
        {
            var wells = await _db.Wells.AsNoTracking()
                .Where(well => well.ModelId == modelId
                               && (well.WellType == "WELL" || well.WellType == "Oil" || well.WellType == "Gas" || well.WellType == "Producer"))
                .ToListAsync(cancellationToken);

            var measurements = await _db.Measurements.AsNoTracking()
                .Where(item => item.ModelId == modelId)
                .ToListAsync(cancellationToken);
            var plastNames = await _db.Plasts.AsNoTracking()
                .Where(plast => plast.ModelId == modelId)
                .ToDictionaryAsync(plast => plast.Id, plast => string.IsNullOrWhiteSpace(plast.Name) ? plast.Id : plast.Name, cancellationToken);

            var candidates = new List<GtmCandidate>();
            foreach (var well in wells)
            {
                var series = measurements
                    .Where(item => item.WellId == well.Id)
                    .OrderBy(item => item.Date)
                    .ToList();
                if (series.Count < 10)
                    continue;

                var last = series.TakeLast(Math.Min(21, series.Count / 2)).ToList();
                var prevCount = Math.Min(21, series.Count - last.Count);
                var prev = series.Skip(series.Count - last.Count - prevCount).Take(prevCount).ToList();
                if (prev.Count < 5)
                    continue;

                var oil0 = prev.Average(item => item.OilRate);
                var oil1 = last.Average(item => item.OilRate);
                var gas0 = prev.Average(item => item.GasRate);
                var gas1 = last.Average(item => item.GasRate);
                var wc0 = WaterCut(prev);
                var wc1 = WaterCut(last);
                var isGas = gas1 >= 20 && oil1 < 12;
                var baseRate = isGas ? gas0 : oil0;
                var endRate = isGas ? gas1 : oil1;
                var decline = baseRate <= 1e-6 ? 0 : 100d * (baseRate - endRate) / baseRate;
                var wcRise = wc1 - wc0;
                var stopped = well.FundStatus is WellFundStatuses.Stopped or WellFundStatuses.Repair;
                var score = Math.Max(0, decline) + Math.Max(0, wcRise) * 0.7 + (stopped ? 20 : 0);
                if (score < _options.AnomalyThresholdPercent && !stopped)
                    continue;

                var name = string.IsNullOrWhiteSpace(well.Name) ? well.Id : well.Name;
                var product = isGas ? "газ" : "нефть";
                var candidate = new GtmCandidate
                {
                    WellId = well.Id,
                    WellName = name,
                    PlastId = well.PlastId,
                    PlastName = well.PlastId != null && plastNames.TryGetValue(well.PlastId, out var plastName) ? plastName : well.PlastId ?? "—",
                    WellType = well.WellType,
                    IsGas = isGas,
                    LastOilRate = Math.Round(oil1, 2),
                    LastGasRate = Math.Round(gas1, 2),
                    LastWaterCut = Math.Round(wc1, 1),
                    FundStatus = well.FundStatus,
                    OilDeclinePercent = Math.Round(decline, 1),
                    WaterCutRisePercent = Math.Round(wcRise, 1),
                    Score = Math.Round(score, 1),
                    Reason = $"{product}: за последние {last.Count} сут Qн {oil1:0.0} т/сут, Qг {gas1:0.0} тыс. м³/сут, обв. {wc1:0.0} %. " +
                             $"Изменение к предыдущим {prev.Count} сут: {(isGas ? "Qг" : "Qн")} {decline:0.0} %, обводнённость {wcRise:+0.0;-0.0;0} п.п. Фонд: {WellFundStatuses.Title(well.FundStatus)}."
                };
                GtmRecommendation.Apply(candidate);
                candidates.Add(candidate);
            }

            return candidates.OrderByDescending(item => item.Score).ToList();
        }

        private static double WaterCut(IReadOnlyList<Measurement> rows)
        {
            var liquid = rows.Sum(item => item.LiquidRate);
            var water = rows.Sum(item => item.WaterRate);
            return liquid <= 0 ? 0 : 100d * water / liquid;
        }
    }
}

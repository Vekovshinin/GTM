using GTM.Data;
using GTM.Models;
using Microsoft.EntityFrameworkCore;

namespace GTM.Services
{
    public sealed class GtmEffectPoint
    {
        public DateTime Date { get; init; }
        public double BaseOil { get; init; }
        public double WithGtmOil { get; init; }
        public double AdditionalOil => WithGtmOil - BaseOil;
        public double? FactOil { get; init; }
    }

    public sealed class GtmEffectResult
    {
        public IReadOnlyList<GtmEffectPoint> Points { get; init; } = Array.Empty<GtmEffectPoint>();
        public double CumulativeAdditional { get; init; }
        public string Notice { get; init; } = string.Empty;
    }

    public interface IGtmEffectService
    {
        Task<GtmEffectResult> EvaluateAsync(
            int modelId,
            string wellId,
            GtmIntervention intervention,
            int horizonDays,
            CancellationToken cancellationToken = default);
    }

    public sealed class GtmEffectService : IGtmEffectService
    {
        private readonly AppDbContext _db;

        public GtmEffectService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<GtmEffectResult> EvaluateAsync(
            int modelId,
            string wellId,
            GtmIntervention intervention,
            int horizonDays,
            CancellationToken cancellationToken = default)
        {
            horizonDays = Math.Clamp(horizonDays, 1, 365);
            var history = await _db.Measurements.AsNoTracking()
                .Where(item => item.ModelId == modelId && item.WellId == wellId)
                .OrderBy(item => item.Date)
                .ToListAsync(cancellationToken);

            if (history.Count < 2)
            {
                return new GtmEffectResult { Notice = "Недостаточно истории по скважине для оценки эффекта ГТМ." };
            }

            var origin = history[0].Date.Date;
            var positives = history.Where(item => item.OilRate > 0).ToList();
            var xs = positives.Select(item => (item.Date.Date - origin).TotalDays).ToArray();
            var ys = positives.Select(item => Math.Log(item.OilRate)).ToArray();
            var (intercept, slope) = Fit(xs, ys);
            var q0 = Math.Exp(intercept);
            var decline = Math.Max(0, -slope);
            double BaseAt(DateTime date) =>
                Math.Max(0, Math.Round(q0 * Math.Exp(-decline * (date.Date - origin).TotalDays), 2));

            var start = intervention.CompletedDate?.Date ?? intervention.PlannedDate.Date;
            var gain = intervention.ActualOilGain ?? intervention.ExpectedOilGain;
            var decay = Math.Max(1, intervention.EffectDecayDays);
            var facts = history.ToDictionary(item => item.Date.Date, item => item.OilRate);

            var points = new List<GtmEffectPoint>();
            for (var i = 0; i <= horizonDays; i++)
            {
                var date = start.AddDays(i);
                var baseOil = BaseAt(date);
                var effect = gain * Math.Exp(-i / (double)decay);
                var withGtm = Math.Round(baseOil + effect, 2);
                facts.TryGetValue(date, out var fact);
                points.Add(new GtmEffectPoint
                {
                    Date = date,
                    BaseOil = baseOil,
                    WithGtmOil = withGtm,
                    FactOil = facts.ContainsKey(date) ? fact : null
                });
            }

            return new GtmEffectResult
            {
                Points = points,
                CumulativeAdditional = Math.Round(points.Sum(item => item.AdditionalOil), 2),
                Notice = $"База: экспоненциальное падение; эффект ГТМ +{gain:0.##} т/сут с затуханием {decay} сут."
            };
        }

        private static (double Intercept, double Slope) Fit(IReadOnlyList<double> x, IReadOnlyList<double> y)
        {
            if (x.Count < 2)
                return (Math.Log(Math.Max(y.FirstOrDefault(), 0.01)), 0);

            var meanX = x.Average();
            var meanY = y.Average();
            var num = 0d;
            var den = 0d;
            for (var i = 0; i < x.Count; i++)
            {
                var dx = x[i] - meanX;
                num += dx * (y[i] - meanY);
                den += dx * dx;
            }

            var slope = den == 0 ? 0 : num / den;
            return (meanY - slope * meanX, slope);
        }
    }
}

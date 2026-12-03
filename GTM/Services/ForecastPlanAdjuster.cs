using GTM.Models;
using GTM.ViewModels;

namespace GTM.Services
{
    public static class ForecastPlanAdjuster
    {
        public static ForecastBundle Apply(
            ForecastBundle source,
            IReadOnlyList<GtmIntervention> plans,
            out string notice)
        {
            notice = string.Empty;
            if (source.Points.Count == 0 || plans.Count == 0)
                return source;

            var active = plans
                .Where(item => item.Status != GtmInterventionStatuses.Cancelled)
                .Where(item => (item.ActualOilGain ?? item.ExpectedOilGain) > 0)
                .ToList();
            if (active.Count == 0)
                return source;

            var points = source.Points.Select(point =>
            {
                if (!point.IsForecast)
                    return point;

                var gain = GainOn(point.Date, active);
                if (gain <= 0)
                    return point;

                var values = point.Values.ToDictionary(
                    item => item.Key,
                    item => Math.Round(Math.Max(0, item.Value + gain), 2, MidpointRounding.AwayFromZero));

                return new ForecastPoint
                {
                    Date = point.Date,
                    Fact = point.Fact,
                    IsForecast = true,
                    Values = values,
                    P10 = point.P10.HasValue ? Math.Round(Math.Max(0, point.P10.Value + gain), 2) : null,
                    P50 = point.P50.HasValue ? Math.Round(Math.Max(0, point.P50.Value + gain), 2) : null,
                    P90 = point.P90.HasValue ? Math.Round(Math.Max(0, point.P90.Value + gain), 2) : null
                };
            }).ToList();

            var methods = source.Methods.Select(method =>
            {
                var eur = points
                    .Where(point => point.IsForecast && point.Values.TryGetValue(method.Key, out _))
                    .Sum(point => point.Values[method.Key]);
                return new ForecastMethodResult
                {
                    Key = method.Key,
                    Title = method.Title,
                    Mae = method.Mae,
                    Formula = method.Formula + " + планы мероприятий",
                    Eur = Math.Round(eur, 2),
                    DeclineD = method.DeclineD,
                    B = method.B,
                    EurP10 = method.EurP10,
                    EurP50 = Math.Round(eur, 2),
                    EurP90 = method.EurP90,
                    Reliable = method.Reliable
                };
            }).ToList();

            notice = "Учтены планы: " + string.Join("; ", active.Select(item =>
                $"{GtmInterventionTypes.Title(item.Type)} с {(item.CompletedDate ?? item.PlannedDate):dd.MM.yyyy} (+{(item.ActualOilGain ?? item.ExpectedOilGain):0.##} т/сут)"));

            return new ForecastBundle
            {
                Points = points,
                Methods = methods,
                BestKey = source.BestKey,
                Notice = string.IsNullOrWhiteSpace(source.Notice) ? null : source.Notice,
                Advice = source.Advice
            };
        }

        private static double GainOn(DateTime date, IReadOnlyList<GtmIntervention> plans)
        {
            var total = 0d;
            foreach (var plan in plans)
            {
                var start = (plan.CompletedDate ?? plan.PlannedDate).Date;
                if (date.Date < start)
                    continue;
                var day = (date.Date - start).TotalDays;
                var gain = plan.ActualOilGain ?? plan.ExpectedOilGain;
                var decay = Math.Max(1, plan.EffectDecayDays);
                total += gain * Math.Exp(-day / decay);
            }

            return total;
        }
    }

    public sealed class BatchCalcRow
    {
        public string ObjectId { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public bool Success { get; init; }
        public string? Message { get; init; }
        public double? AverageFact { get; init; }
        public int AnomalyDays { get; init; }
        public double? Mae { get; init; }
        public double? Eur { get; init; }
        public double? EurWithPlans { get; init; }
        public string? BestMethod { get; init; }
        public string DetailUrl { get; init; } = string.Empty;
    }
}

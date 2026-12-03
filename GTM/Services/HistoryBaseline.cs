using GTM.ViewModels;

namespace GTM.Services
{
    public static class HistoryBaseline
    {
        public static RetrospectiveAnalysisResult Apply(
            RetrospectiveAnalysisResult source,
            string? method,
            double anomalyPercent)
        {
            if (!source.IsSuccess || source.Days.Count == 0 || string.IsNullOrWhiteSpace(method) || method == RetroMethods.Linear)
                return source;

            var days = source.Days.Select(day =>
            {
                var values = day.Parameters.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value);
                return new RetrospectiveDayRow
                {
                    Date = day.Date,
                    DayIndex = day.DayIndex,
                    HasMeasurement = day.HasMeasurement,
                    Parameters = values
                };
            }).ToList();

            foreach (var line in source.Lines.Where(item => item.IsReady))
            {
                var series = days.Select(day => day.Parameters.TryGetValue(line.Key, out var value) ? value : null).ToList();
                var calculated = method == RetroMethods.Smooth
                    ? Smooth(series)
                    : Arps(series);
                for (var i = 0; i < days.Count; i++)
                {
                    var current = series[i];
                    if (current == null)
                        continue;
                    var calc = calculated[i];
                    double relative = 0;
                    double absolute = 0;
                    var anomaly = false;
                    if (current.HasFact)
                    {
                        absolute = Math.Round(current.Fact - calc, 2, MidpointRounding.AwayFromZero);
                        relative = calc == 0
                            ? (current.Fact == 0 ? 0 : 100)
                            : Math.Round(absolute / calc * 100d, 2, MidpointRounding.AwayFromZero);
                        anomaly = Math.Abs(relative) > anomalyPercent;
                    }

                    days[i].Parameters[line.Key] = new DayParameterValue
                    {
                        Calculated = calc,
                        HasFact = current.HasFact,
                        Fact = current.Fact,
                        AbsoluteDeviation = absolute,
                        RelativeDeviationPercent = relative,
                        IsAnomaly = anomaly
                    };
                }
            }

            var primary = source.Lines.FirstOrDefault()?.Key ?? "OilRate";
            var lines = source.Lines.Select(line => new ParameterLine
            {
                Key = line.Key,
                Title = line.Title,
                Unit = line.Unit,
                IsReady = line.IsReady,
                Notice = RetroMethods.Title(method),
                Slope = line.Slope,
                Intercept = line.Intercept,
                AverageActual = line.AverageActual,
                FactDayCount = line.FactDayCount,
                AnomalyDayCount = days.Count(day => day.Parameters.TryGetValue(line.Key, out var value) && value.IsAnomaly)
            }).ToList();

            days = days.Select(day =>
            {
                day.Parameters.TryGetValue(primary, out var oil);
                return new RetrospectiveDayRow
                {
                    Date = day.Date,
                    DayIndex = day.DayIndex,
                    HasMeasurement = day.HasMeasurement,
                    FactOilRate = oil?.Fact ?? 0,
                    CalculatedOilRate = oil?.Calculated ?? 0,
                    AbsoluteDeviation = oil?.AbsoluteDeviation ?? 0,
                    RelativeDeviationPercent = oil?.RelativeDeviationPercent ?? 0,
                    IsAnomaly = oil?.IsAnomaly ?? false,
                    Parameters = day.Parameters
                };
            }).ToList();

            return new RetrospectiveAnalysisResult
            {
                IsSuccess = true,
                Notice = source.Notice,
                WellId = source.WellId,
                WellName = source.WellName,
                AsOfDate = source.AsOfDate,
                WindowStart = source.WindowStart,
                Slope = source.Slope,
                Intercept = source.Intercept,
                Lines = lines,
                Days = days,
                AnomalyDayCount = lines.FirstOrDefault(item => item.Key == primary)?.AnomalyDayCount ?? 0,
                FactDayCount = source.FactDayCount,
                AverageActualOilRate = source.AverageActualOilRate
            };
        }

        private static double[] Smooth(IReadOnlyList<DayParameterValue?> series)
        {
            const double alpha = 0.35;
            var result = new double[series.Count];
            double level = series.FirstOrDefault(item => item is { HasFact: true })?.Fact ?? 0;
            for (var i = 0; i < series.Count; i++)
            {
                result[i] = Math.Round(level, 2, MidpointRounding.AwayFromZero);
                if (series[i] is { HasFact: true } point)
                    level = alpha * point.Fact + (1 - alpha) * level;
            }

            return result;
        }

        private static double[] Arps(IReadOnlyList<DayParameterValue?> series)
        {
            var points = series
                .Select((value, index) => (Index: index, Value: value))
                .Where(item => item.Value is { HasFact: true, Fact: > 0 })
                .ToList();
            if (points.Count < 2)
                return series.Select(item => item?.Fact ?? 0).ToArray();

            var x = points.Select(item => (double)item.Index).ToArray();
            var y = points.Select(item => Math.Log(item.Value!.Fact)).ToArray();
            var (intercept, slope) = RetrospectiveCalculator.Fit(x, y);
            var q0 = Math.Exp(intercept);
            var decline = Math.Max(0, -slope);
            return Enumerable.Range(0, series.Count)
                .Select(index => Math.Round(Math.Max(0, q0 * Math.Exp(-decline * index)), 2, MidpointRounding.AwayFromZero))
                .ToArray();
        }
    }
}

using GTM.ViewModels;

namespace GTM.Services
{
    public readonly record struct OilRatePoint(DateTime Date, double OilRate);

    public sealed class FactDay
    {
        public DateTime Date { get; init; }
        public IReadOnlyDictionary<string, double> Values { get; init; } =
            new Dictionary<string, double>();
    }

    /// <summary>
    /// Идеальная линия — линейная регрессия q = kx + b по замеру нефти в выбранном периоде.
    /// x — порядковый номер дня (0, 1, 2…), y — фактический дебит.
    /// Аномалия — модуль относительного отклонения строго больше 10 %.
    /// </summary>
    public static class RetrospectiveCalculator
    {
        public const int WindowDays = 30;
        public const double AnomalyThresholdPercent = 10d;
        public const int RateDecimals = 2;

        public static (DateTime WindowStart, DateTime WindowEndExclusive, DateTime AsOfDay) CreateWindow(DateTime asOfDate)
        {
            var asOfDay = DateTime.SpecifyKind(asOfDate.Date, DateTimeKind.Utc);
            return CreateWindow(asOfDay.AddDays(-(WindowDays - 1)), asOfDay);
        }

        public static (DateTime WindowStart, DateTime WindowEndExclusive, DateTime AsOfDay) CreateWindow(DateTime periodFrom, DateTime periodTo)
        {
            var start = DateTime.SpecifyKind(periodFrom.Date, DateTimeKind.Utc);
            var end = DateTime.SpecifyKind(periodTo.Date, DateTimeKind.Utc);
            if (end < start)
                (start, end) = (end, start);

            return (start, end.AddDays(1), end);
        }

        public static RetrospectiveAnalysisResult Calculate(
            string wellId,
            string wellName,
            DateTime asOfDay,
            DateTime windowStart,
            IReadOnlyList<ParameterDay>? parameterDays = null)
        {
            var facts = (parameterDays ?? Array.Empty<ParameterDay>())
                .Select(day => new FactDay
                {
                    Date = day.Date,
                    Values = MeasurementParameters.All.ToDictionary(item => item.Key, item => day.Get(item.Key))
                })
                .ToList();

            return CalculateFromFacts(wellId, wellName, asOfDay, windowStart, MeasurementParameters.All, facts);
        }

        public static RetrospectiveAnalysisResult CalculateFromFacts(
            string objectId,
            string objectName,
            DateTime asOfDay,
            DateTime windowStart,
            IReadOnlyList<ParameterDefinition> definitions,
            IReadOnlyList<FactDay> factDays,
            double? anomalyThresholdPercent = null)
        {
            var threshold = anomalyThresholdPercent ?? AnomalyThresholdPercent;
            var periodStart = windowStart.Date;
            var periodEnd = asOfDay.Date;
            var measured = (factDays ?? Array.Empty<FactDay>())
                .Where(day => day.Date.Date >= periodStart && day.Date.Date <= periodEnd)
                .GroupBy(day => day.Date.Date)
                .Select(group => group.First())
                .OrderBy(day => day.Date)
                .ToList();

            if (measured.Count == 0)
            {
                return new RetrospectiveAnalysisResult
                {
                    IsSuccess = true,
                    Notice = $"В выбранном периоде с {periodStart:dd.MM.yyyy} по {periodEnd:dd.MM.yyyy} нет ни одного фактического замера.",
                    WellId = objectId,
                    WellName = objectName,
                    AsOfDate = asOfDay,
                    WindowStart = windowStart
                };
            }

            if (measured.Count < 2)
            {
                return RetrospectiveAnalysisResult.Fail(
                    $"В периоде с {periodStart:dd.MM.yyyy} по {periodEnd:dd.MM.yyyy} только один день с замером. Для линейной регрессии нужны минимум два.");
            }

            var lines = definitions
                .Select(definition => FitParameter(definition, measured, periodStart))
                .ToList();
            var ready = lines.Where(line => line.IsReady).ToDictionary(line => line.Key);
            var byDate = measured.ToDictionary(day => day.Date.Date);

            var length = (periodEnd - periodStart).Days;
            var days = Enumerable.Range(0, length + 1)
                .Select(index => BuildDay(periodStart.AddDays(index), index, byDate, ready, threshold))
                .ToList();

            lines = lines
                .Select(line => new ParameterLine
                {
                    Key = line.Key,
                    Title = line.Title,
                    Unit = line.Unit,
                    IsReady = line.IsReady,
                    Slope = line.Slope,
                    Intercept = line.Intercept,
                    AverageActual = line.AverageActual,
                    FactDayCount = line.FactDayCount,
                    AnomalyDayCount = days.Count(day =>
                        day.Parameters.TryGetValue(line.Key, out var value) && value.IsAnomaly)
                })
                .ToList();

            var primary = lines.FirstOrDefault(line => line.Key is "OilRate" or "RemainingOil" or "ReservoirPressure")
                          ?? lines[0];

            return new RetrospectiveAnalysisResult
            {
                IsSuccess = true,
                WellId = objectId,
                WellName = objectName,
                AsOfDate = asOfDay,
                WindowStart = windowStart,
                Slope = primary.Slope,
                Intercept = primary.Intercept,
                CalculatedOilRate = days[^1].CalculatedOilRate,
                AverageActualOilRate = primary.AverageActual,
                AnomalyDayCount = primary.AnomalyDayCount,
                FactDayCount = primary.FactDayCount,
                Lines = lines,
                Days = days,
                ParameterDays = Array.Empty<ParameterDay>()
            };
        }

        private static ParameterLine FitParameter(
            ParameterDefinition definition,
            IReadOnlyList<FactDay> measured,
            DateTime periodStart)
        {
            var x = measured.Select(day => (double)(day.Date.Date - periodStart).Days).ToArray();
            var y = measured.Select(day => day.Values.TryGetValue(definition.Key, out var value) ? value : 0).ToArray();
            var (slope, intercept) = Fit(x, y);

            return new ParameterLine
            {
                Key = definition.Key,
                Title = definition.Title,
                Unit = definition.Unit,
                IsReady = true,
                Slope = slope,
                Intercept = intercept,
                AverageActual = RoundRate(y.Average()),
                FactDayCount = measured.Count
            };
        }

        private static RetrospectiveDayRow BuildDay(
            DateTime date,
            int dayIndex,
            IReadOnlyDictionary<DateTime, FactDay> measured,
            IReadOnlyDictionary<string, ParameterLine> lines,
            double anomalyThresholdPercent)
        {
            var hasMeasurement = measured.TryGetValue(date.Date, out var source);
            var values = new Dictionary<string, DayParameterValue>();
            foreach (var line in lines.Values)
            {
                var calculatedRaw = line.Slope * dayIndex + line.Intercept;
                var factRaw = hasMeasurement && source != null && source.Values.TryGetValue(line.Key, out var raw)
                    ? raw
                    : 0;
                values[line.Key] = CreateValue(hasMeasurement, factRaw, calculatedRaw, anomalyThresholdPercent);
            }

            values.TryGetValue("OilRate", out var oil);
            values.TryGetValue("DailyOilRate", out var plastOil);
            var primary = oil ?? plastOil;
            return new RetrospectiveDayRow
            {
                Date = DateTime.SpecifyKind(date.Date, DateTimeKind.Utc),
                DayIndex = dayIndex,
                HasMeasurement = hasMeasurement,
                FactOilRate = primary?.Fact ?? 0,
                CalculatedOilRate = primary?.Calculated ?? 0,
                AbsoluteDeviation = primary?.AbsoluteDeviation ?? 0,
                RelativeDeviationPercent = primary?.RelativeDeviationPercent ?? 0,
                IsAnomaly = primary?.IsAnomaly ?? false,
                Parameters = values
            };
        }

        private static DayParameterValue CreateValue(
            bool hasFact,
            double factRaw,
            double calculatedRaw,
            double anomalyThresholdPercent)
        {
            var calculated = RoundRate(calculatedRaw);
            if (!hasFact)
            {
                return new DayParameterValue { Calculated = calculated };
            }

            var fact = RoundRate(factRaw);
            var absolute = RoundRate(fact - calculated);
            var relative = calculated == 0
                ? (fact == 0 ? 0 : Math.Round(Math.CopySign(100d, fact), RateDecimals, MidpointRounding.AwayFromZero))
                : Math.Round(absolute / calculated * 100d, RateDecimals, MidpointRounding.AwayFromZero);

            return new DayParameterValue
            {
                Calculated = calculated,
                HasFact = true,
                Fact = fact,
                AbsoluteDeviation = absolute,
                RelativeDeviationPercent = relative,
                IsAnomaly = Math.Abs(relative) > anomalyThresholdPercent
            };
        }

        public static (double Slope, double Intercept) Fit(IReadOnlyList<double> x, IReadOnlyList<double> y)
        {
            var meanX = x.Average();
            var meanY = y.Average();
            var numerator = 0d;
            var denominator = 0d;
            for (var i = 0; i < x.Count; i++)
            {
                var dx = x[i] - meanX;
                numerator += dx * (y[i] - meanY);
                denominator += dx * dx;
            }

            var slope = denominator == 0 ? 0 : numerator / denominator;
            return (slope, meanY - slope * meanX);
        }

        private static double RoundRate(double value) =>
            Math.Round(value, RateDecimals, MidpointRounding.AwayFromZero);
    }
}

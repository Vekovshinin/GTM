namespace GTM.ViewModels
{
    public sealed class WellOption
    {
        public string Id { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
    }

    public sealed class BaselineSample
    {
        public DateTime Date { get; init; }
        public double OilRate { get; init; }
    }

    public sealed class DayParameterValue
    {
        public double Calculated { get; init; }
        public bool HasFact { get; init; }
        public double Fact { get; init; }
        public double AbsoluteDeviation { get; init; }
        public double RelativeDeviationPercent { get; init; }
        public bool IsAnomaly { get; init; }
    }

    public sealed class ParameterLine
    {
        public string Key { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string Unit { get; init; } = string.Empty;
        public bool IsReady { get; init; }
        public string? Notice { get; init; }
        public double Slope { get; init; }
        public double Intercept { get; init; }
        public double? AverageActual { get; init; }
        public int AnomalyDayCount { get; init; }
        public int FactDayCount { get; init; }
    }

    public sealed class RetrospectiveDayRow
    {
        public DateTime Date { get; init; }
        public int DayIndex { get; init; }
        public bool HasMeasurement { get; init; }
        public double FactOilRate { get; init; }
        public double CalculatedOilRate { get; init; }
        public double AbsoluteDeviation { get; init; }
        public double RelativeDeviationPercent { get; init; }
        public bool IsAnomaly { get; init; }
        public Dictionary<string, DayParameterValue> Parameters { get; init; } = new();
    }

    public sealed class RetrospectiveAnalysisResult
    {
        public bool IsSuccess { get; init; }
        public string? ErrorMessage { get; init; }
        public string? Notice { get; init; }

        public string WellId { get; init; } = string.Empty;
        public string WellName { get; init; } = string.Empty;
        public DateTime AsOfDate { get; init; }
        public DateTime WindowStart { get; init; }

        public double Slope { get; init; }
        public double Intercept { get; init; }
        public double? CalculatedOilRate { get; init; }
        public double? AverageActualOilRate { get; init; }
        public int AnomalyDayCount { get; init; }
        public int FactDayCount { get; init; }

        public IReadOnlyList<BaselineSample> Baseline { get; init; } = Array.Empty<BaselineSample>();
        public IReadOnlyList<ParameterLine> Lines { get; init; } = Array.Empty<ParameterLine>();
        public IReadOnlyList<RetrospectiveDayRow> Days { get; init; } = Array.Empty<RetrospectiveDayRow>();
        public IReadOnlyList<ParameterDay> ParameterDays { get; init; } = Array.Empty<ParameterDay>();

        public ParameterLine? Line(string key) => Lines.FirstOrDefault(item => item.Key == key);

        public string WellTitle =>
            string.IsNullOrWhiteSpace(WellName) || string.Equals(WellName, WellId, StringComparison.Ordinal)
                ? WellId
                : $"{WellName} ({WellId})";

        public static RetrospectiveAnalysisResult Fail(string message) => new()
        {
            IsSuccess = false,
            ErrorMessage = message
        };
    }
}

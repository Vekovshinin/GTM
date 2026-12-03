namespace GTM.ViewModels
{
    public sealed class AnomalyFinding
    {
        public DateTime Date { get; init; }
        public string ParameterKey { get; init; } = string.Empty;
        public string ParameterTitle { get; init; } = string.Empty;
        public string Unit { get; init; } = string.Empty;
        public double Fact { get; init; }
        public double Calculated { get; init; }
        public double DeviationPercent { get; init; }
        public string Severity { get; init; } = "moderate";
        public string Description { get; init; } = string.Empty;
    }

    public sealed class ReportChartImage
    {
        public string Title { get; init; } = string.Empty;
        public byte[] Png { get; init; } = Array.Empty<byte>();
    }

    public sealed class ReportInsightDocument
    {
        public string ExecutiveSummary { get; init; } = string.Empty;
        public IReadOnlyList<string> WellJudgments { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> FieldJudgments { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> PlastJudgments { get; init; } = Array.Empty<string>();
        public IReadOnlyList<AnomalyFinding> Anomalies { get; init; } = Array.Empty<AnomalyFinding>();
        public IReadOnlyList<string> ForecastConclusions { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> Recommendations { get; init; } = Array.Empty<string>();
        public IReadOnlyList<ReportChartImage> Charts { get; init; } = Array.Empty<ReportChartImage>();
    }
}

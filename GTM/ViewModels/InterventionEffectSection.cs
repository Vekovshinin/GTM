namespace GTM.ViewModels
{
    public sealed class InterventionEffectSection
    {
        public List<InterventionEffectRow> Items { get; init; } = new();
        public bool ShowCharts { get; init; }
        public string ParameterTitle { get; init; } = "Дебит нефти";
        public string Unit { get; init; } = "т/сут";
        public SavedRateForecast? WithoutPlans { get; init; }
        public SavedRateForecast? WithPlans { get; init; }
        public string? MissingMessage { get; init; }
        public string ForecastUrl { get; init; } = "/constructor";
        public string WithPlansUrl { get; init; } = "/constructor";
    }

    public sealed class InterventionEffectRow
    {
        public string When { get; init; } = string.Empty;
        public string Type { get; init; } = string.Empty;
        public string Well { get; init; } = string.Empty;
        public string Plast { get; init; } = string.Empty;
        public string Status { get; init; } = string.Empty;
        public string Gain { get; init; } = string.Empty;
    }

    public sealed class SavedRateForecast
    {
        public bool Found { get; init; }
        public string Method { get; init; } = string.Empty;
        public string When { get; init; } = string.Empty;
        public string[] Labels { get; init; } = Array.Empty<string>();
        public double?[] Fact { get; init; } = Array.Empty<double?>();
        public double?[] Rate { get; init; } = Array.Empty<double?>();
    }
}

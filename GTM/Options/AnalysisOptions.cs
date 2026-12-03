namespace GTM.Options
{
    public sealed class AnalysisOptions
    {
        public const string SectionName = "Analysis";

        public string OilRateUnit { get; set; } = "т/сут";
        public string LiquidRateUnit { get; set; } = "м³/сут";
        public string GasRateUnit { get; set; } = "тыс. м³/сут";
        public string WaterRateUnit { get; set; } = "м³/сут";
        public string PressureUnit { get; set; } = "атм";
        public string TemperatureUnit { get; set; } = "°C";
        public double AnomalyThresholdPercent { get; set; } = 10d;
        public int DefaultHorizonDays { get; set; } = 30;
        public int DefaultMaWindow { get; set; } = 3;
        public string StorageRoot { get; set; } = "App_Data/models";
    }
}

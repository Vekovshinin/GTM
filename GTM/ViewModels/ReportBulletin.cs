namespace GTM.ViewModels
{
    public sealed class ReportBulletin
    {
        public string Headline { get; set; } = string.Empty;
        public List<string> Summary { get; set; } = new();
        public List<string> Fund { get; set; } = new();
        public List<ReportWellLine> Wells { get; set; } = new();
        public List<string> Forecast { get; set; } = new();
        public List<string> Quality { get; set; } = new();
        public List<string> Plans { get; set; } = new();
    }

    public sealed class ReportWellLine
    {
        public string WellId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Plast { get; set; } = string.Empty;
        public double Oil { get; set; }
        public double Gas { get; set; }
        public double WaterCut { get; set; }
        public double DeclinePercent { get; set; }
        public double ForecastEur { get; set; }
    }
}

using System.ComponentModel.DataAnnotations;

namespace GTM.ViewModels
{
    public sealed class ReportSettingsInput
    {
        [Required(ErrorMessage = "Укажите название отчёта")]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        public string Scope { get; set; } = "well";
        public string? WellId { get; set; }
        public string? PlastId { get; set; }

        [DataType(DataType.Date)]
        public DateTime PeriodFrom { get; set; }

        [DataType(DataType.Date)]
        public DateTime PeriodTo { get; set; }

        [Range(1, 365)]
        public int HorizonDays { get; set; } = 30;

        public bool IncludeForecast { get; set; } = true;
        public bool IncludePlans { get; set; } = true;
        public bool IncludeQuality { get; set; } = true;
        public bool IncludeEconomics { get; set; } = true;

        [Range(3, 30)]
        public int TopCount { get; set; } = 10;
    }
}

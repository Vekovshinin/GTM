using System.ComponentModel.DataAnnotations;

namespace GTM.Models
{
    public static class ReportScopes
    {
        public const string Well = "well";
        public const string Plast = "plast";
        public const string All = "all";

        public static string Title(string? scope) => scope switch
        {
            Well => "Одна скважина",
            Plast => "Пласт",
            _ => "Все скважины"
        };
    }

    public class FieldReport
    {
        [Key]
        public int Id { get; set; }

        public int JobId { get; set; }
        public ConstructorJob? Job { get; set; }

        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(16)]
        public string Scope { get; set; } = ReportScopes.Well;

        public string? WellId { get; set; }
        public string? PlastId { get; set; }
        public DateTime PeriodFrom { get; set; }
        public DateTime PeriodTo { get; set; }
        public int HorizonDays { get; set; } = 30;
        public bool IncludeForecast { get; set; } = true;
        public bool IncludePlans { get; set; } = true;
        public bool IncludeQuality { get; set; } = true;
        public bool IncludeEconomics { get; set; } = true;
        public int TopCount { get; set; } = 10;

        public string BodyJson { get; set; } = "{}";
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

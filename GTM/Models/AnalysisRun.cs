using System.ComponentModel.DataAnnotations;

namespace GTM.Models
{
    public static class AnalysisRunKinds
    {
        public const string Retro = "Retro";
        public const string Forecast = "Forecast";
        public const string Report = "Report";
    }

    public class AnalysisRun
    {
        [Key]
        public int Id { get; set; }

        public int JobId { get; set; }
        public ConstructorJob? Job { get; set; }

        [Required, MaxLength(32)]
        public string Kind { get; set; } = AnalysisRunKinds.Retro;

        [Required, MaxLength(16)]
        public string Target { get; set; } = "well";

        public string? WellId { get; set; }
        public string? PlastId { get; set; }
        public string? Parameter { get; set; }

        public DateTime? PeriodFrom { get; set; }
        public DateTime? PeriodTo { get; set; }
        public int? HorizonDays { get; set; }

        public string ParametersJson { get; set; } = "{}";
        public string ResultJson { get; set; } = "{}";

        public string CreatedBy { get; set; } = "Администратор";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

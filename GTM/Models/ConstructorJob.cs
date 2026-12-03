using System.ComponentModel.DataAnnotations;

namespace GTM.Models
{
    public class ConstructorJob
    {
        [Key]
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
        public int ModelId { get; set; }
        public GtmModel? Model { get; set; }
        public DateTime AsOfDate { get; set; }
        public string? Comment { get; set; }
        public string Status { get; set; } = "InProgress";
        public string CreatedBy { get; set; } = "Администратор";
        public DateTime CreatedAt { get; set; }
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }

        /// <summary>JSON настроек ретроспективы и прогноза.</summary>
        public string? AnalysisSettingsJson { get; set; }

        public List<AnalysisRun> AnalysisRuns { get; set; } = new();
        public List<FieldReport> Reports { get; set; } = new();
        public List<GtmIntervention> Interventions { get; set; } = new();
    }
}

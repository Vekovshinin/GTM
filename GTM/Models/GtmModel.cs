using System.ComponentModel.DataAnnotations;

namespace GTM.Models
{
    public class GtmModel
    {
        [Key]
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
        public string? FieldName { get; set; }
        public string? GroupName { get; set; }
        public string Status { get; set; } = "Loaded";
        public DateTime AsOfDate { get; set; }
        public string? Comment { get; set; }
        public string Software { get; set; } = "GTM";
        public string Version { get; set; } = "1.0";
        public string CreatedBy { get; set; } = "Администратор";
        public DateTime CreatedAt { get; set; }
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }

        /// <summary>Относительный путь к исходному ZIP в App_Data.</summary>
        public string? ArchivePath { get; set; }

        public List<ModelFile> Files { get; set; } = new();
        public List<ConstructorJob> Jobs { get; set; } = new();
        public List<Well> Wells { get; set; } = new();
        public List<Plast> Plasts { get; set; } = new();
        public List<PvtProperty> PvtProperties { get; set; } = new();
        public List<GtmIntervention> Interventions { get; set; } = new();
    }
}

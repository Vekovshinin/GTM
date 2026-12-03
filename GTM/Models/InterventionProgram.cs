using System.ComponentModel.DataAnnotations;

namespace GTM.Models
{
    public class InterventionProgram
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public int ModelId { get; set; }
        public GtmModel? Model { get; set; }

        public string Status { get; set; } = "Draft";
        public string? Comment { get; set; }
        public string CreatedBy { get; set; } = "Администратор";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public List<GtmIntervention> Items { get; set; } = new();
    }
}

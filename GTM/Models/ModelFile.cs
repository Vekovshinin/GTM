using System.ComponentModel.DataAnnotations;

namespace GTM.Models
{
    public class ModelFile
    {
        [Key]
        public int Id { get; set; }

        public int ModelId { get; set; }
        public GtmModel? Model { get; set; }

        public string Name { get; set; } = string.Empty;
        public string Extension { get; set; } = string.Empty;
        public string Category { get; set; } = "Прочее";
        public long SizeBytes { get; set; }

        /// <summary>Относительный путь к файлу на диске.</summary>
        public string? StoragePath { get; set; }
    }
}

using System.ComponentModel.DataAnnotations;

namespace GTM.Models
{
    public static class MeasurementQualityFlags
    {
        public const string None = "";
        public const string Gap = "Gap";
        public const string Duplicate = "Duplicate";
        public const string Outlier = "Outlier";
        public const string Manual = "Manual";
    }

    public class Measurement
    {
        [Key]
        public int Id { get; set; }

        public DateTime Date { get; set; }

        public int ModelId { get; set; }
        public string WellId { get; set; } = string.Empty;
        public Well? Well { get; set; }

        public double OilRate { get; set; }
        public double LiquidRate { get; set; }
        public double GasRate { get; set; }
        public double WaterRate { get; set; }

        public double BHP { get; set; }
        public double WHP { get; set; }
        public double Temperature { get; set; }

        /// <summary>Флаги качества через запятую: Gap,Duplicate,Outlier,Manual.</summary>
        public string QualityFlags { get; set; } = string.Empty;
    }
}

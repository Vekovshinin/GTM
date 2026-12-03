using System.ComponentModel.DataAnnotations;

namespace GTM.Models
{
    public class PvtProperty
    {
        [Key]
        public int Id { get; set; }

        public int ModelId { get; set; }
        public GtmModel? Model { get; set; }

        /// <summary>Плотность нефти, т/м³.</summary>
        public double OilDensity { get; set; } = 0.85;

        /// <summary>Плотность газа, кг/м³.</summary>
        public double GasDensity { get; set; } = 0.75;

        /// <summary>Объёмный коэффициент нефти Bo.</summary>
        public double Bo { get; set; } = 1.2;

        /// <summary>Объёмный коэффициент газа Bg.</summary>
        public double Bg { get; set; } = 0.005;

        /// <summary>Газовый фактор Rs, м³/м³.</summary>
        public double Rs { get; set; } = 80;

        public string? SourceFile { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

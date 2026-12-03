using System.ComponentModel.DataAnnotations;

namespace GTM.Models
{
    public class PlastMeasurement
    {
        [Key]
        public int Id { get; set; }

        public DateTime Date { get; set; }

        public int ModelId { get; set; }
        public string PlastId { get; set; } = string.Empty;
        public Plast? Plast { get; set; }

        public double ReservoirPressure { get; set; }
        public double Porosity { get; set; }
        public double Permeability { get; set; }

        /// <summary>Остаточные запасы нефти, тыс. т.</summary>
        public double RemainingOil { get; set; }

        /// <summary>Остаточные запасы газа, млн м³.</summary>
        public double RemainingGas { get; set; }

        /// <summary>Накопленная добыча нефти, тыс. т.</summary>
        public double CumulativeOil { get; set; }

        /// <summary>Накопленная добыча газа, млн м³.</summary>
        public double CumulativeGas { get; set; }

        public double RecoveryFactorOil { get; set; }
        public double RecoveryFactorGas { get; set; }

        /// <summary>Суммарный дебит нефти по скважинам пласта, т/сут.</summary>
        public double DailyOilRate { get; set; }

        /// <summary>Суммарный дебит газа по скважинам пласта, тыс. м³/сут.</summary>
        public double DailyGasRate { get; set; }

        /// <summary>Обводнённость, %.</summary>
        public double WaterCut { get; set; }
    }
}

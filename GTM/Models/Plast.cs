using System.ComponentModel.DataAnnotations;

namespace GTM.Models
{
    public class Plast
    {
        public string Id { get; set; } = string.Empty;

        public int ModelId { get; set; }
        public GtmModel? Model { get; set; }

        public string Name { get; set; } = string.Empty;
        public string FluidType { get; set; } = "Oil";

        public double InitialPressure { get; set; }
        public double CurrentPressure { get; set; }
        public double Porosity { get; set; }
        public double Permeability { get; set; }
        public double Area { get; set; }
        public double Thickness { get; set; }
        public double OilSaturation { get; set; }
        public double GasSaturation { get; set; }
        public double InitialOilReserves { get; set; }
        public double InitialGasReserves { get; set; }
        public double RemainingOilReserves { get; set; }
        public double RemainingGasReserves { get; set; }

        public string AreaSource { get; set; } = DataProvenance.Assumption;
        public string ThicknessSource { get; set; } = DataProvenance.Assumption;
        public string PorositySource { get; set; } = DataProvenance.Assumption;
        public string PermeabilitySource { get; set; } = DataProvenance.Assumption;
        public string PressureSource { get; set; } = DataProvenance.Assumption;
        public string ReservesSource { get; set; } = DataProvenance.Assumption;

        public List<PlastMeasurement> Measurements { get; set; } = new();
        public List<Well> Wells { get; set; } = new();
    }
}

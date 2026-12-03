using CsvHelper.Configuration.Attributes;
using CsvHelper.TypeConversion;

namespace GTM.Models
{
    // Класс для чтения history.csv
    public class HistoryCsvRow
    {
        [Name("Date")]
        [TypeConverter(typeof(DateTimeConverter))]
        public DateTime Date { get; set; }

        [Name("WellID")]
        public string WellID { get; set; } = string.Empty;

        [Name("Q_oil")]
        public double Q_oil { get; set; }

        [Name("Q_liquid")]
        public double Q_liquid { get; set; }

        [Name("Q_gas")]
        public double Q_gas { get; set; }

        [Name("Q_water")]
        public double Q_water { get; set; }

        [Name("P_bhp")]
        public double P_bhp { get; set; }

        [Name("P_whp")]
        public double P_whp { get; set; }

        [Name("Temperature")]
        public double Temperature { get; set; }
    }

    // Класс для чтения wells_topology.csv
    public class WellCsvRow
    {
        [Name("ID")]
        public string ID { get; set; } = string.Empty;

        [Name("Name")]
        public string Name { get; set; } = string.Empty;

        [Name("Type")]
        public string WellType { get; set; } = "Oil";

        [Name("Status")]
        public string Status { get; set; } = "Active";

        [Name("CoordX")]
        public double CoordX { get; set; }

        [Name("CoordY")]
        public double CoordY { get; set; }

        [Optional]
        [Name("PlastID")]
        public string? PlastID { get; set; }
    }

    public class PlastCsvRow
    {
        [Name("PlastID")]
        public string PlastID { get; set; } = string.Empty;

        [Name("Name")]
        public string Name { get; set; } = string.Empty;

        [Optional]
        [Name("FluidType")]
        public string FluidType { get; set; } = "Oil";

        [Name("InitialPressure")]
        public double InitialPressure { get; set; }

        [Name("CurrentPressure")]
        public double CurrentPressure { get; set; }

        [Name("Porosity")]
        public double Porosity { get; set; }

        [Name("Permeability")]
        public double Permeability { get; set; }

        [Optional]
        [Name("Area")]
        public double Area { get; set; }

        [Optional]
        [Name("Thickness")]
        public double Thickness { get; set; }

        [Optional]
        [Name("OilSaturation")]
        public double OilSaturation { get; set; }

        [Optional]
        [Name("GasSaturation")]
        public double GasSaturation { get; set; }

        [Optional]
        [Name("InitialOilReserves")]
        public double InitialOilReserves { get; set; }

        [Optional]
        [Name("InitialGasReserves")]
        public double InitialGasReserves { get; set; }
    }
}
namespace GTM.ViewModels
{
    public sealed class ParameterDefinition
    {
        public string Key { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string Unit { get; init; } = string.Empty;
    }

    public sealed class ParameterDay
    {
        public DateTime Date { get; init; }
        public double OilRate { get; init; }
        public double LiquidRate { get; init; }
        public double GasRate { get; init; }
        public double WaterRate { get; init; }
        public double BHP { get; init; }
        public double WHP { get; init; }
        public double Temperature { get; init; }

        public double Get(string key) => key switch
        {
            "LiquidRate" => LiquidRate,
            "GasRate" => GasRate,
            "WaterRate" => WaterRate,
            "BHP" => BHP,
            "WHP" => WHP,
            "Temperature" => Temperature,
            _ => OilRate
        };
    }

    public static class MeasurementParameters
    {
        public static readonly IReadOnlyList<ParameterDefinition> All = new[]
        {
            new ParameterDefinition { Key = "OilRate", Title = "Дебит нефти", Unit = "т/сут" },
            new ParameterDefinition { Key = "LiquidRate", Title = "Дебит жидкости", Unit = "м³/сут" },
            new ParameterDefinition { Key = "GasRate", Title = "Дебит газа", Unit = "тыс. м³/сут" },
            new ParameterDefinition { Key = "WaterRate", Title = "Дебит воды", Unit = "м³/сут" },
            new ParameterDefinition { Key = "BHP", Title = "Забойное давление", Unit = "атм" },
            new ParameterDefinition { Key = "WHP", Title = "Устьевое давление", Unit = "атм" },
            new ParameterDefinition { Key = "Temperature", Title = "Температура", Unit = "°C" }
        };

        public static ParameterDefinition Resolve(string? key) =>
            All.FirstOrDefault(item => item.Key == key) ?? All[0];
    }
}

namespace GTM.ViewModels
{
    public sealed class PlastParameterDay
    {
        public DateTime Date { get; init; }
        public double ReservoirPressure { get; init; }
        public double RemainingOil { get; init; }
        public double RemainingGas { get; init; }
        public double RecoveryFactorOil { get; init; }
        public double RecoveryFactorGas { get; init; }
        public double DailyOilRate { get; init; }
        public double DailyGasRate { get; init; }
        public double WaterCut { get; init; }
        public double Porosity { get; init; }
        public double Permeability { get; init; }

        public double Get(string key) => key switch
        {
            "RemainingOil" => RemainingOil,
            "RemainingGas" => RemainingGas,
            "RecoveryFactorOil" => RecoveryFactorOil,
            "RecoveryFactorGas" => RecoveryFactorGas,
            "DailyOilRate" => DailyOilRate,
            "DailyGasRate" => DailyGasRate,
            "WaterCut" => WaterCut,
            "Porosity" => Porosity,
            "Permeability" => Permeability,
            _ => ReservoirPressure
        };
    }

    public static class PlastParameters
    {
        public static readonly IReadOnlyList<ParameterDefinition> All = new[]
        {
            new ParameterDefinition { Key = "ReservoirPressure", Title = "Пластовое давление", Unit = "атм" },
            new ParameterDefinition { Key = "RemainingOil", Title = "Остаточные запасы нефти", Unit = "тыс. т" },
            new ParameterDefinition { Key = "RemainingGas", Title = "Остаточные запасы газа", Unit = "млн м³" },
            new ParameterDefinition { Key = "RecoveryFactorOil", Title = "КИН", Unit = "%" },
            new ParameterDefinition { Key = "RecoveryFactorGas", Title = "КИГ", Unit = "%" },
            new ParameterDefinition { Key = "DailyOilRate", Title = "Дебит нефти пласта", Unit = "т/сут" },
            new ParameterDefinition { Key = "DailyGasRate", Title = "Дебит газа пласта", Unit = "тыс. м³/сут" },
            new ParameterDefinition { Key = "WaterCut", Title = "Обводнённость", Unit = "%" },
            new ParameterDefinition { Key = "Porosity", Title = "Пористость", Unit = "д.ед." },
            new ParameterDefinition { Key = "Permeability", Title = "Проницаемость", Unit = "мД" }
        };

        public static ParameterDefinition Resolve(string? key) =>
            All.FirstOrDefault(item => item.Key == key) ?? All[0];
    }

    public sealed class PlastLifeEstimate
    {
        public double RemainingOil { get; init; }
        public double RemainingGas { get; init; }
        public double DailyOilRate { get; init; }
        public double DailyGasRate { get; init; }
        public double? OilLifeDays { get; init; }
        public double? GasLifeDays { get; init; }
        public double RecoveryFactorOil { get; init; }
        public double RecoveryFactorGas { get; init; }
        public double ReservoirPressure { get; init; }
        public string Summary { get; init; } = string.Empty;
    }
}

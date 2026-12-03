using System.Text.Json;

namespace GTM.ViewModels
{
    public sealed class AnalysisSettings
    {
        public string RetroMethod { get; set; } = RetroMethods.Linear;
        public List<string> ForecastMethodKeys { get; set; } = new() { ForecastMethods.ArpsModified };
        public List<string> ParameterKeys { get; set; } = new();
        public int Horizon { get; set; } = 30;
        public int MaWindow { get; set; } = 3;
        public double AnomalyPercent { get; set; } = 10;
        public double TerminalDeclinePerYear { get; set; } = 0.08;

        public static AnalysisSettings Parse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new AnalysisSettings();
            try
            {
                return JsonSerializer.Deserialize<AnalysisSettings>(json) ?? new AnalysisSettings();
            }
            catch (JsonException)
            {
                return new AnalysisSettings();
            }
        }

        public string ToJson() => JsonSerializer.Serialize(this);
    }

    public static class RetroMethods
    {
        public const string Linear = "linear";
        public const string Smooth = "smooth";
        public const string Arps = "arps_hist";

        public static readonly IReadOnlyList<(string Key, string Title, string Description)> All = new[]
        {
            (Linear, "Линейная регрессия", "МНК: y = kx + b. Базовая линия для короткого окна и поиска отклонений."),
            (Smooth, "Экспоненциальное сглаживание", "Оперативный контроль: расчёт тянется за фактом с весом α = 0.35. Хорош для суточной сводки."),
            (Arps, "Кривая Арпса на истории", "Расчётная линия — экспоненциальное падение, подобранное по факту. Физичнее прямой для дебита.")
        };

        public static string Title(string? key) =>
            All.FirstOrDefault(item => item.Key == key).Title ?? "Линейная регрессия";
    }
}

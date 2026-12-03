namespace GTM.Models
{
    public static class DataProvenance
    {
        public const string Import = "Import";
        public const string Calculated = "Calculated";
        public const string Assumption = "Assumption";

        public static string Title(string? code) => code switch
        {
            Import => "Импорт",
            Calculated => "Расчёт",
            Assumption => "Допущение",
            _ => code ?? "—"
        };
    }
}

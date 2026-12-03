using System.ComponentModel.DataAnnotations;

namespace GTM.Models
{
    public static class WellFundStatuses
    {
        public const string Active = "Active";
        public const string Stopped = "Stopped";
        public const string Repair = "Repair";
        public const string InjectionPpd = "InjectionPPD";

        public static string Title(string? status) => status switch
        {
            Active => "В работе",
            Stopped => "Остановлена",
            Repair => "В ремонте",
            InjectionPpd => "ППД",
            _ => status ?? "—"
        };
    }

    public class Well
    {
        public string Id { get; set; } = string.Empty;

        public int ModelId { get; set; }
        public GtmModel? Model { get; set; }

        public string Name { get; set; } = string.Empty;
        public string WellType { get; set; } = "Oil";
        public string Status { get; set; } = "Active";

        /// <summary>Статус фонда: Active / Stopped / Repair / InjectionPPD.</summary>
        public string FundStatus { get; set; } = WellFundStatuses.Active;

        public double DowntimeDays { get; set; }
        public double CalendarDays { get; set; } = 30;

        public double CoordinateX { get; set; }
        public double CoordinateY { get; set; }

        public string? PlastId { get; set; }
        public Plast? Plast { get; set; }

        public List<Measurement> Measurements { get; set; } = new();

        public double ExploitationFactor =>
            CalendarDays <= 0 ? 0 : Math.Clamp((CalendarDays - DowntimeDays) / CalendarDays, 0, 1);
    }
}

using System.ComponentModel.DataAnnotations;

namespace GTM.Models
{
    public static class GtmInterventionTypes
    {
        public const string Grp = "GRP";
        public const string Zbs = "ZBS";
        public const string Opz = "OPZ";
        public const string Gs = "GS";
        public const string Ppd = "PPD";
        public const string Other = "Other";

        public static readonly IReadOnlyList<(string Key, string Title, string FullName)> All = new[]
        {
            (Grp, "ГРП", "гидроразрыв пласта"),
            (Zbs, "ЗБС", "зарезка бокового ствола"),
            (Opz, "ОПЗ", "обработка призабойной зоны"),
            (Gs, "ГС", "горизонтальная скважина"),
            (Ppd, "ППД", "поддержание пластового давления / закачка"),
            (Other, "Прочее", "прочее геолого-техническое мероприятие")
        };

        public static string Title(string key)
        {
            var item = All.FirstOrDefault(x => x.Key == key);
            return string.IsNullOrEmpty(item.Title) ? key : item.Title;
        }

        public static string FullName(string key)
        {
            var item = All.FirstOrDefault(x => x.Key == key);
            return string.IsNullOrEmpty(item.FullName) ? key : item.FullName;
        }

        /// <summary>Короткое имя с расшифровкой: «ГРП (гидроразрыв пласта)».</summary>
        public static string TitleWithExpand(string key)
        {
            var item = All.FirstOrDefault(x => x.Key == key);
            if (string.IsNullOrEmpty(item.Title))
                return key;
            return $"{item.Title} ({item.FullName})";
        }
    }

    public static class GtmInterventionStatuses
    {
        public const string Planned = "Planned";
        public const string InProgress = "InProgress";
        public const string Done = "Done";
        public const string Cancelled = "Cancelled";
    }

    public class GtmIntervention
    {
        [Key]
        public int Id { get; set; }

        public int ModelId { get; set; }
        public GtmModel? Model { get; set; }

        public int? JobId { get; set; }
        public ConstructorJob? Job { get; set; }

        public int? ProgramId { get; set; }
        public InterventionProgram? Program { get; set; }

        public string? WellId { get; set; }
        public string? PlastId { get; set; }

        [Required, MaxLength(32)]
        public string Type { get; set; } = GtmInterventionTypes.Other;

        [Required, MaxLength(32)]
        public string Status { get; set; } = GtmInterventionStatuses.Planned;

        public DateTime PlannedDate { get; set; }
        public DateTime? CompletedDate { get; set; }

        /// <summary>Ожидаемый прирост дебита нефти, т/сут.</summary>
        public double ExpectedOilGain { get; set; }

        /// <summary>Фактический прирост дебита нефти, т/сут.</summary>
        public double? ActualOilGain { get; set; }

        /// <summary>Срок затухания эффекта, сут.</summary>
        public int EffectDecayDays { get; set; } = 180;

        public string? Comment { get; set; }
        public string CreatedBy { get; set; } = "Администратор";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}

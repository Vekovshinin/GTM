namespace GTM.ViewModels
{
    /// <summary>
    /// Цветовой тон KPI: зелёный = хорошо, жёлтый = средне, красный = плохо.
    /// </summary>
    public static class KpiTone
    {
        public const string Ok = "kpi--ok";
        public const string Warn = "kpi--warn";
        public const string Bad = "kpi--bad";
        public const string Neutral = "";

        /// <summary>Чем меньше значение, тем лучше (аномалии, MAE, обводнённость, пропуски).</summary>
        public static string LowerIsBetter(double value, double warnAt, double badAt)
        {
            if (value >= badAt) return Bad;
            if (value >= warnAt) return Warn;
            return Ok;
        }

        /// <summary>Чем больше значение, тем лучше (дебит, запасы, Кэкс).</summary>
        public static string HigherIsBetter(double value, double badBelow, double warnBelow)
        {
            if (value < badBelow) return Bad;
            if (value < warnBelow) return Warn;
            return Ok;
        }

        /// <summary>Значение рядом с целевым (например, К компенсации ≈ 1).</summary>
        public static string NearTarget(double value, double target, double warnDelta, double badDelta)
        {
            var delta = Math.Abs(value - target);
            if (delta >= badDelta) return Bad;
            if (delta >= warnDelta) return Warn;
            return Ok;
        }

        public static string CountPresence(int count) =>
            count <= 0 ? Warn : Ok;

        public static string OilRate(double rateTonsPerDay) =>
            HigherIsBetter(rateTonsPerDay, badBelow: 1.0, warnBelow: 5.0);

        public static string GasRate(double rate) =>
            HigherIsBetter(rate, badBelow: 0.5, warnBelow: 2.0);

        public static string WaterCutPercent(double percent) =>
            LowerIsBetter(percent, warnAt: 40, badAt: 70);

        public static string AnomalyDays(int count, int periodDays)
        {
            if (periodDays <= 0) periodDays = 30;
            var share = 100d * count / periodDays;
            return LowerIsBetter(share, warnAt: 10, badAt: 25);
        }

        public static string DeclineSlope(double slope) =>
            // сильное падение дебита — плохо
            slope <= -0.5 ? Bad : slope < -0.05 ? Warn : Ok;

        public static string Mae(double mae, double? typicalLevel)
        {
            if (!typicalLevel.HasValue || typicalLevel.Value <= 1e-6)
                return LowerIsBetter(mae, warnAt: 1.0, badAt: 3.0);

            var relative = 100d * mae / typicalLevel.Value;
            return LowerIsBetter(relative, warnAt: 10, badAt: 25);
        }

        public static string MaeRank(double mae, double bestMae)
        {
            if (bestMae <= 1e-9)
                return Ok;
            var ratio = mae / bestMae;
            if (ratio <= 1.15) return Ok;
            if (ratio <= 2.0) return Warn;
            return Bad;
        }

        public static string ExploitationFactor(double factor) =>
            HigherIsBetter(factor, badBelow: 0.7, warnBelow: 0.9);

        public static string VoidageRatio(double ratio) =>
            NearTarget(ratio, target: 1.0, warnDelta: 0.25, badDelta: 0.5);

        public static string QualityIssues(int count) =>
            LowerIsBetter(count, warnAt: 1, badAt: 10);

        public static string RemainingShare(double remaining, double initial)
        {
            if (initial <= 1e-6)
                return remaining > 0 ? Ok : Bad;
            return HigherIsBetter(100d * remaining / initial, badBelow: 15, warnBelow: 35);
        }

        public static string RecoveryFactorPercent(double percent) =>
            // умеренный КИН — норма; очень низкий — плохо; очень высокий — осторожно
            percent < 5 ? Bad : percent < 15 ? Warn : percent <= 55 ? Ok : Warn;

        public static string LifeDays(double? days) =>
            !days.HasValue ? Warn : HigherIsBetter(days.Value, badBelow: 180, warnBelow: 730);

        public static string Pressure(double current, double initial)
        {
            if (initial <= 1e-6)
                return current > 0 ? Ok : Bad;
            return HigherIsBetter(100d * current / initial, badBelow: 40, warnBelow: 60);
        }

        public static string CandidateScore(double score) =>
            // высокий балл = приоритетный кандидат (плохое состояние скважины)
            score >= 40 ? Bad : score >= 20 ? Warn : Ok;

        public static string Provenance(string? source) => source switch
        {
            Models.DataProvenance.Import => Ok,
            Models.DataProvenance.Calculated => Warn,
            Models.DataProvenance.Assumption => Bad,
            _ => Neutral
        };
    }
}

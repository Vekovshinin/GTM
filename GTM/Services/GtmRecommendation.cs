using GTM.Models;

namespace GTM.Services
{
    public static class GtmEconomics
    {
        public const double OilPriceRubPerTon = 30000;

        public static decimal CostRub(string? type) => type switch
        {
            GtmInterventionTypes.Grp => 25_000_000,
            GtmInterventionTypes.Zbs => 45_000_000,
            GtmInterventionTypes.Opz => 3_500_000,
            GtmInterventionTypes.Gs => 80_000_000,
            GtmInterventionTypes.Ppd => 12_000_000,
            _ => 1_000_000
        };

        public static double? PaybackDays(string? type, double gainTonsPerDay)
        {
            if (gainTonsPerDay <= 0.05)
                return null;
            return (double)CostRub(type) / (gainTonsPerDay * OilPriceRubPerTon);
        }
    }

    public static class GtmRecommendation
    {
        public static void Apply(GtmCandidate candidate)
        {
            var stopped = candidate.FundStatus is WellFundStatuses.Stopped or WellFundStatuses.Repair;
            string type;
            double gain;
            string note;

            if (candidate.IsGas)
            {
                type = GtmInterventionTypes.Opz;
                gain = Math.Max(0.3, candidate.LastOilRate * 0.15);
                note = "газовая скважина: обработка призабойной зоны, прирост дан по конденсату";
            }
            else if (stopped || candidate.LastOilRate < 2 && candidate.OilDeclinePercent >= 40)
            {
                type = GtmInterventionTypes.Zbs;
                gain = Math.Max(2, candidate.LastOilRate * 0.8 + 2);
                note = stopped
                    ? "скважина не в работе, зарезка рассматривается отдельно от работающего фонда"
                    : "дебит ниже 2 т/сут при продолжающемся падении";
            }
            else if (candidate.WaterCutRisePercent >= 8 && candidate.LastWaterCut >= 35)
            {
                type = GtmInterventionTypes.Opz;
                gain = Math.Round(Math.Max(0.5, candidate.LastOilRate * 0.12), 1);
                note = "растёт обводнённость на работающей скважине";
            }
            else if (candidate.OilDeclinePercent >= 20 && candidate.LastOilRate >= 8)
            {
                type = GtmInterventionTypes.Grp;
                gain = Math.Round(Math.Max(1, candidate.LastOilRate * candidate.OilDeclinePercent / 100d * 0.45), 1);
                note = "падение дебита за последние недели при сохраняющемся притоке";
            }
            else
            {
                type = GtmInterventionTypes.Opz;
                gain = Math.Round(Math.Max(0.4, candidate.LastOilRate * 0.1), 1);
                note = "умеренное изменение режима, сначала обработка призабойной зоны";
            }

            candidate.SuggestedType = type;
            candidate.SuggestedGain = Math.Round(gain, 1);
            candidate.EffectDays = 180;
            candidate.SuggestionNote = note;
        }
    }
}

using GTM.Models;
using GTM.Services;
using GTM.ViewModels;

namespace GTM.Tests;

public class ForecastPlanAdjusterTests
{
    [Fact]
    public void Apply_Adds_Gain_Only_On_Forecast_Days()
    {
        var start = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc);
        var bundle = new ForecastBundle
        {
            BestKey = ForecastMethods.ArpsHyp,
            Methods =
            [
                new ForecastMethodResult
                {
                    Key = ForecastMethods.ArpsHyp,
                    Title = "Арпс",
                    Mae = 1,
                    Formula = "base",
                    Eur = 30
                }
            ],
            Points =
            [
                new ForecastPoint
                {
                    Date = start.AddDays(-1),
                    IsForecast = false,
                    Fact = 10,
                    Values = new Dictionary<string, double> { [ForecastMethods.ArpsHyp] = 10 }
                },
                new ForecastPoint
                {
                    Date = start,
                    IsForecast = true,
                    Values = new Dictionary<string, double> { [ForecastMethods.ArpsHyp] = 8 }
                },
                new ForecastPoint
                {
                    Date = start.AddDays(1),
                    IsForecast = true,
                    Values = new Dictionary<string, double> { [ForecastMethods.ArpsHyp] = 7 }
                }
            ]
        };

        var plans = new List<GtmIntervention>
        {
            new()
            {
                Type = GtmInterventionTypes.Grp,
                Status = GtmInterventionStatuses.Planned,
                PlannedDate = start,
                ExpectedOilGain = 5,
                EffectDecayDays = 1000
            }
        };

        var adjusted = ForecastPlanAdjuster.Apply(bundle, plans, out var notice);

        Assert.Contains("ГРП", notice);
        Assert.Equal(10, adjusted.Points[0].Values[ForecastMethods.ArpsHyp]);
        Assert.True(adjusted.Points[1].Values[ForecastMethods.ArpsHyp] > 8);
        Assert.True(adjusted.Methods[0].Eur > 15);
    }
}

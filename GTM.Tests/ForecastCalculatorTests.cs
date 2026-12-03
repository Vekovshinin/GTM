using GTM.ViewModels;

namespace GTM.Tests;

public class ForecastCalculatorTests
{
    [Fact]
    public void Hyperbolic_Arps_Produces_Positive_Eur_And_Bands()
    {
        var history = BuildDeclineHistory(30, q0: 20, decline: 0.01);
        var bundle = ForecastCalculator.Build(
            history,
            "OilRate",
            slope: -0.1,
            intercept: 20,
            periodEnd: history[^1].Date,
            horizonDays: 30,
            movingAverageWindow: 3,
            methodKeys: new[] { ForecastMethods.ArpsHyp });

        Assert.Null(bundle.Notice);
        var method = Assert.Single(bundle.Methods);
        Assert.Equal(ForecastMethods.ArpsHyp, method.Key);
        Assert.True(method.Eur > 0);
        Assert.True(method.EurP10 >= method.EurP90 || method.EurP10 > 0);
        Assert.Contains(bundle.Points, point => point.IsForecast && point.P50.HasValue);
    }

    [Fact]
    public void Exponential_Arps_Fits_Synthetic_Decline()
    {
        var history = BuildDeclineHistory(20, q0: 15, decline: 0.02);
        var bundle = ForecastCalculator.Build(
            history,
            "OilRate",
            slope: -0.2,
            intercept: 15,
            periodEnd: history[^1].Date,
            horizonDays: 10,
            movingAverageWindow: 3,
            methodKeys: new[] { ForecastMethods.ArpsExp });

        var method = Assert.Single(bundle.Methods);
        Assert.True(method.Mae >= 0);
        Assert.True(method.Eur > 0);
        Assert.True(method.DeclineD >= 0);
    }

    private static List<RetrospectiveDayRow> BuildDeclineHistory(int days, double q0, double decline)
    {
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var rows = new List<RetrospectiveDayRow>();
        for (var i = 0; i < days; i++)
        {
            var q = Math.Round(q0 * Math.Exp(-decline * i), 2);
            rows.Add(new RetrospectiveDayRow
            {
                Date = start.AddDays(i),
                DayIndex = i,
                HasMeasurement = true,
                FactOilRate = q,
                CalculatedOilRate = q,
                Parameters = new Dictionary<string, DayParameterValue>
                {
                    ["OilRate"] = new DayParameterValue
                    {
                        HasFact = true,
                        Fact = q,
                        Calculated = q
                    }
                }
            });
        }

        return rows;
    }
}

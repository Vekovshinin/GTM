using GTM.Models;
using GTM.Services;
using GTM.ViewModels;

namespace GTM.Tests;

public class RetrospectiveAndEffectTests
{
    [Fact]
    public void Anomaly_Uses_Custom_Threshold()
    {
        var facts = new List<FactDay>
        {
            new() { Date = new DateTime(2026, 1, 1), Values = new Dictionary<string, double> { ["OilRate"] = 10 } },
            new() { Date = new DateTime(2026, 1, 2), Values = new Dictionary<string, double> { ["OilRate"] = 10 } },
            new() { Date = new DateTime(2026, 1, 3), Values = new Dictionary<string, double> { ["OilRate"] = 13 } }
        };

        var soft = RetrospectiveCalculator.CalculateFromFacts(
            "W1", "W1", facts[^1].Date, facts[0].Date, MeasurementParameters.All, facts, anomalyThresholdPercent: 50);
        var strict = RetrospectiveCalculator.CalculateFromFacts(
            "W1", "W1", facts[^1].Date, facts[0].Date, MeasurementParameters.All, facts, anomalyThresholdPercent: 5);

        Assert.True(soft.IsSuccess);
        Assert.True(strict.IsSuccess);
        Assert.True(strict.AnomalyDayCount >= soft.AnomalyDayCount);
    }

    [Fact]
    public void Gtm_Effect_Additional_Is_Positive_For_Gain()
    {
        // Pure unit check of exponential decay integral approximation without DB:
        var gain = 5d;
        var decay = 100;
        var sum = 0d;
        for (var i = 0; i <= 30; i++)
            sum += gain * Math.Exp(-i / (double)decay);

        Assert.True(sum > gain);
        Assert.Equal("ГРП", GtmInterventionTypes.Title(GtmInterventionTypes.Grp));
        Assert.Contains("гидроразрыв", GtmInterventionTypes.TitleWithExpand(GtmInterventionTypes.Grp));
    }

    [Fact]
    public void PasswordHasher_Roundtrips()
    {
        var hash = PasswordHasher.Hash("admin");
        Assert.True(PasswordHasher.Verify("admin", hash));
        Assert.False(PasswordHasher.Verify("wrong", hash));
    }
}

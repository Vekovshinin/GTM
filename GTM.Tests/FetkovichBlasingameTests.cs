using GTM.Models;
using GTM.Services;

namespace GTM.Tests;

public class FetkovichBlasingameTests
{
    [Fact]
    public void Missing_Bhp_Is_Calculated_From_Wellhead()
    {
        var measures = new List<Measurement>
        {
            new() { OilRate = 12, WHP = 20, Temperature = 50, Date = new DateTime(2026, 1, 1) },
            new() { OilRate = 11, WHP = 20, Temperature = 50, Date = new DateTime(2026, 1, 2) }
        };
        var plast = new Plast
        {
            InitialPressure = 180,
            Thickness = 10,
            Porosity = 0.2,
            Area = 300,
            Permeability = 0,
            PermeabilitySource = DataProvenance.Assumption,
            OilSaturation = 0.6
        };

        var rock = FetkovichBlasingame.Estimate(measures, plast, null, 4);

        Assert.Contains("расчёт", rock.FlowingPressureSource);
        Assert.InRange(rock.FlowingPressureAtm, 21, 179);
        Assert.True(rock.PermeabilityMd > 0);
        Assert.Contains("расчёт", rock.PermeabilitySource);
    }

    [Fact]
    public void Measured_Bhp_Is_Kept()
    {
        var measures = new List<Measurement>
        {
            new() { OilRate = 10, BHP = 95, WHP = 15 }
        };
        var rock = FetkovichBlasingame.Estimate(measures, new Plast { InitialPressure = 200, Permeability = 40, PermeabilitySource = DataProvenance.Import, Thickness = 8, Porosity = 0.18, Area = 200 }, null, 1);
        Assert.Equal("замер Pзаб", rock.FlowingPressureSource);
        Assert.Equal(95, rock.FlowingPressureAtm, 0);
        Assert.Equal("импорт", rock.PermeabilitySource);
    }

    [Fact]
    public void Fetkovich_Future_Declines()
    {
        var rates = Enumerable.Range(0, 20).Select(i => 20 * Math.Exp(-0.01 * i)).ToList();
        var offsets = Enumerable.Range(0, 20).Select(i => (double)i).ToList();
        var future = Enumerable.Range(20, 10).Select(i => (double)i).ToList();
        var rock = FetkovichBlasingame.Estimate(Array.Empty<Measurement>(), null, null, 1);
        var series = FetkovichBlasingame.Fetkovich(rates, offsets, future, rock);
        Assert.Equal(10, series.Future.Length);
        Assert.True(series.Future[0] >= series.Future[^1]);
        Assert.Contains("Феткович", series.Formula);
    }
}

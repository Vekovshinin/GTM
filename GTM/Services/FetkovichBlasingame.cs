using GTM.Models;

namespace GTM.Services
{
    public sealed class ReservoirContext
    {
        public double InitialPressureAtm { get; init; }
        public double FlowingPressureAtm { get; init; }
        public string FlowingPressureSource { get; init; } = string.Empty;
        public double PermeabilityMd { get; init; }
        public string PermeabilitySource { get; init; } = string.Empty;
        public double Skin { get; init; }
        public string SkinSource { get; init; } = string.Empty;
        public double ThicknessM { get; init; }
        public double Porosity { get; init; }
        public double ViscosityCp { get; init; }
        public double FormationVolumeFactor { get; init; }
        public double TotalCompressibility { get; init; }
        public double DrainageRadiusM { get; init; }
        public double WellRadiusM { get; init; } = 0.1;
        public double OilRateTons { get; init; }
        public string Summary { get; init; } = string.Empty;
    }

    public sealed class TypeCurveSeries
    {
        public double[] History { get; init; } = Array.Empty<double>();
        public double[] Future { get; init; } = Array.Empty<double>();
        public string Formula { get; init; } = string.Empty;
        public double DeclinePerDay { get; init; }
    }

    /// <summary>
    /// Считает забойное давление, проницаемость и скин, если в замерах их нет,
    /// и строит прогноз Фетковича и Блазингейма.
    /// </summary>
    public static class FetkovichBlasingame
    {
        public static ReservoirContext Estimate(
            IReadOnlyList<Measurement> measurements,
            Plast? plast,
            PvtProperty? pvt,
            int producingWells)
        {
            var rates = measurements.Where(item => item.OilRate > 0).ToList();
            var oil = rates.Count == 0 ? 0 : rates.TakeLast(Math.Min(7, rates.Count)).Average(item => item.OilRate);
            var temperature = measurements.Where(item => item.Temperature > 0).Select(item => item.Temperature).DefaultIfEmpty(60).Average();
            var pi = plast?.InitialPressure > 20 ? plast.InitialPressure : 180;
            var depth = pi / 0.105;
            var density = pvt?.OilDensity > 0.4 ? pvt.OilDensity : 0.85;
            var bo = pvt?.Bo > 0.8 ? pvt.Bo : 1.2;
            var viscosity = Math.Max(0.4, 3.2 * Math.Exp(-0.015 * (temperature - 20)));
            var ct = 1.6e-4;
            var thickness = plast?.Thickness > 0 ? plast.Thickness : 12;
            var porosity = plast is { Porosity: > 0 and < 0.45 } ? plast.Porosity : 0.18;
            var saturation = plast is { OilSaturation: > 0 } ? plast.OilSaturation : 0.65;
            var areaKm = plast?.Area > 0 ? plast.Area : 250;
            var areaM2 = areaKm * 1000d;
            var wells = Math.Max(1, producingWells);
            var re = Math.Sqrt(areaM2 / (Math.PI * wells));
            var rw = 0.1;
            var lnTerm = Math.Log(Math.Max(2, re / rw)) - 0.75;

            string pwfSource;
            double pwf;
            var recentBhp = measurements.Where(item => item.BHP > 5).OrderByDescending(item => item.Date).Take(7).Select(item => item.BHP).ToList();
            var recentWhp = measurements.Where(item => item.WHP > 1).OrderByDescending(item => item.Date).Take(7).Select(item => item.WHP).ToList();
            if (recentBhp.Count > 0)
            {
                pwf = recentBhp.Average();
                pwfSource = "замер Pзаб";
            }
            else if (recentWhp.Count > 0)
            {
                pwf = recentWhp.Average() + 0.082 * depth;
                pwfSource = "расчёт Pзаб = Pуст + ρgh";
            }
            else
            {
                pwf = 0.6 * pi;
                pwfSource = "расчёт: депрессия 40% от Pпл";
            }

            var reservoirNow = plast?.CurrentPressure > 20
                ? plast.CurrentPressure
                : (plast?.InitialPressure > 20 ? plast.InitialPressure * 0.85 : pi * 0.85);
            if (pwf >= reservoirNow)
                pwf = reservoirNow * 0.8;
            var drawdown = Math.Max(5, reservoirNow - pwf);
            var qM3 = oil / density;
            var skinRate = rates.Count == 0
                ? oil
                : Median(rates.Select(item => item.OilRate));
            var qSkin = skinRate / density;

            double permeability;
            string permeabilitySource;
            double skin;
            string skinSource;
            var givenK = plast?.Permeability ?? 0;
            var kIsMeasured = plast?.PermeabilitySource == DataProvenance.Import && givenK > 0;
            if (kIsMeasured)
            {
                permeability = givenK;
                permeabilitySource = "импорт";
                skin = qSkin <= 0
                    ? 0
                    : (permeability * thickness * drawdown) / (18.4 * viscosity * bo * qSkin) - lnTerm;
                skinSource = "расчёт по Дарси при известной k";
            }
            else
            {
                skin = 0;
                skinSource = "принято s = 0, k подобрана по дебиту";
                permeability = qM3 <= 0
                    ? Math.Max(givenK, 10)
                    : qM3 * 18.4 * viscosity * bo * lnTerm / (thickness * drawdown);
                permeabilitySource = "расчёт по радиальной формуле Дарси";
            }

            if (skin < -3 || skin > 15)
            {
                skinSource = $"расчёт по Дарси дал s={skin:0.0}, вне диапазона −3…15; для прогноза принято s=0";
                skin = 0;
            }
            permeability = Math.Clamp(permeability, 0.1, 5000);

            var summary =
                $"Pпл={pi:0.#} атм, Pзаб={pwf:0.#} атм ({pwfSource}), k={permeability:0.#} мД ({permeabilitySource}), s={skin:0.0} ({skinSource}), " +
                $"h={thickness:0.#} м, m={porosity:0.00}, μ={viscosity:0.00} сП, Bo={bo:0.00}, ct={ct:0.00E+0} 1/атм, Rк={re:0.#} м. " +
                $"Нефтенасыщенность {saturation:0.00} использована в объёме пор.";

            return new ReservoirContext
            {
                InitialPressureAtm = pi,
                FlowingPressureAtm = pwf,
                FlowingPressureSource = pwfSource,
                PermeabilityMd = permeability,
                PermeabilitySource = permeabilitySource,
                Skin = skin,
                SkinSource = skinSource,
                ThicknessM = thickness,
                Porosity = porosity,
                ViscosityCp = viscosity,
                FormationVolumeFactor = bo,
                TotalCompressibility = ct,
                DrainageRadiusM = re,
                OilRateTons = oil,
                Summary = summary
            };
        }

        public static TypeCurveSeries Fetkovich(
            IReadOnlyList<double> historyRates,
            IReadOnlyList<double> dayOffsets,
            IReadOnlyList<double> futureOffsets,
            ReservoirContext rock)
        {
            var positives = historyRates.Select((rate, index) => (rate, index)).Where(item => item.rate > 0).ToList();
            if (positives.Count < 2)
                return Flat(historyRates, futureOffsets.Count, "Феткович: мало точек");

            var qEnd = positives.TakeLast(Math.Min(5, positives.Count)).Average(item => item.rate);
            var tEnd = dayOffsets[positives[^1].index];
            var area = Math.PI * rock.DrainageRadiusM * rock.DrainageRadiusM;
            var poreOilM3 = area * rock.ThicknessM * rock.Porosity * 0.65 / Math.Max(0.8, rock.FormationVolumeFactor);
            var qM3 = Math.Max(0.01, qEnd / 0.85);
            var drawdown = Math.Max(1, rock.InitialPressureAtm - rock.FlowingPressureAtm);
            var di = qM3 / Math.Max(1, poreOilM3 * rock.TotalCompressibility * drawdown);
            var observed = ObservedDecline(positives, dayOffsets);
            di = Math.Clamp(Math.Min(di, Math.Max(observed, 1e-4)), 1e-4, 0.02);

            double At(double time) => Math.Max(0, qEnd * Math.Exp(-di * (time - tEnd)));
            return new TypeCurveSeries
            {
                History = dayOffsets.Select(time => Round(At(time))).ToArray(),
                Future = futureOffsets.Select(time => Round(At(time))).ToArray(),
                DeclinePerDay = di,
                Formula = $"Феткович: q={qEnd:0.00}·e^(−{di:0.00000}·Δt). {rock.Summary}"
            };
        }

        public static TypeCurveSeries Blasingame(
            IReadOnlyList<double> historyRates,
            int futureDays,
            ReservoirContext rock)
        {
            var drawdown = Math.Max(1, rock.InitialPressureAtm - rock.FlowingPressureAtm);
            var cum = 0d;
            var xs = new List<double>();
            var ys = new List<double>();
            foreach (var rate in historyRates)
            {
                if (rate <= 0)
                    continue;
                cum += rate;
                var materialTime = cum / rate;
                xs.Add(materialTime);
                ys.Add(Math.Log(rate / drawdown));
            }

            if (xs.Count < 3)
                return Flat(historyRates, futureDays, "Блазингейм: мало точек");

            var (intercept, slope) = Fit(xs, ys);
            var decline = Math.Clamp(-slope, 1e-5, 0.2);
            double Predict(double materialTime) =>
                Math.Max(0, drawdown * Math.Exp(intercept - decline * materialTime));

            var history = new double[historyRates.Count];
            cum = 0;
            for (var i = 0; i < historyRates.Count; i++)
            {
                var rate = historyRates[i];
                if (rate <= 0)
                {
                    history[i] = history.Length > 0 && i > 0 ? history[i - 1] : 0;
                    continue;
                }

                cum += rate;
                history[i] = Round(Predict(cum / rate));
            }

            var future = new double[futureDays];
            var lastQ = historyRates.LastOrDefault(item => item > 0);
            if (lastQ <= 0)
                lastQ = 1;
            var di = Math.Clamp(decline, 1e-4, 0.02);
            var q = lastQ;
            for (var i = 0; i < futureDays; i++)
            {
                q *= Math.Exp(-di);
                future[i] = Round(q);
            }

            return new TypeCurveSeries
            {
                History = history,
                Future = future,
                DeclinePerDay = decline,
                Formula = $"Блазингейм: q/Δp от материального времени tмб=Qнак/q, D={decline:0.00000} 1/сут. {rock.Summary}"
            };
        }

        private static TypeCurveSeries Flat(IReadOnlyList<double> history, int future, string formula)
        {
            var level = history.LastOrDefault(item => item > 0);
            return new TypeCurveSeries
            {
                History = Enumerable.Repeat(Round(level), history.Count).ToArray(),
                Future = Enumerable.Repeat(Round(level), future).ToArray(),
                Formula = formula
            };
        }

        private static double ObservedDecline(IReadOnlyList<(double rate, int index)> positives, IReadOnlyList<double> dayOffsets)
        {
            var recent = positives.TakeLast(Math.Min(20, positives.Count)).ToList();
            if (recent.Count < 4)
                return 0.005;
            var q0 = recent.Take(3).Average(item => item.rate);
            var q1 = recent.TakeLast(3).Average(item => item.rate);
            var dt = Math.Max(1, dayOffsets[recent[^1].index] - dayOffsets[recent[0].index]);
            if (q0 <= 0 || q1 <= 0)
                return 0.005;
            return Math.Clamp(Math.Log(q0 / q1) / dt, 0, 0.04);
        }

        private static double Median(IEnumerable<double> values)
        {
            var list = values.OrderBy(item => item).ToList();
            if (list.Count == 0)
                return 0;
            return list[list.Count / 2];
        }

        private static (double Intercept, double Slope) Fit(IReadOnlyList<double> x, IReadOnlyList<double> y)
        {
            var meanX = x.Average();
            var meanY = y.Average();
            var num = 0d;
            var den = 0d;
            for (var i = 0; i < x.Count; i++)
            {
                var dx = x[i] - meanX;
                num += dx * (y[i] - meanY);
                den += dx * dx;
            }

            var slope = den == 0 ? 0 : num / den;
            return (meanY - slope * meanX, slope);
        }

        private static double Round(double value) =>
            Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}

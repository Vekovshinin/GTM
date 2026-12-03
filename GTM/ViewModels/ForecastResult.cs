using GTM.Models;

namespace GTM.ViewModels
{
    public sealed class ForecastMethodInfo
    {
        public string Key { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public bool Recommended { get; init; }
    }

    public static class ForecastMethods
    {
        public const string Arps = "arps";
        public const string ArpsExp = "arps_exp";
        public const string ArpsHyp = "arps_hyp";
        public const string ArpsHarmonic = "arps_harm";
        public const string ArpsModified = "arps_mod";
        public const string Duong = "duong";
        public const string Fetkovich = "fetkovich";
        public const string Blasingame = "blasingame";
        public const string Base = "base";
        public const string MovingAverage = "ma";
        public const string Trend = "trend";

        public static readonly IReadOnlyList<ForecastMethodInfo> All = new[]
        {
            new ForecastMethodInfo
            {
                Key = ArpsModified,
                Title = "Арпс с предельным темпом",
                Description = "Гипербола до минимального годового падения Dmin, далее экспонента. Так ограничивают завышение EUR (SPEE Monograph 4).",
                Recommended = true
            },
            new ForecastMethodInfo
            {
                Key = ArpsHyp,
                Title = "Арпс гиперболический",
                Description = "q = q0·(1+bDt)^(−1/b), 0 < b ≤ 1. Классика J.J. Arps (1945) для истощения."
            },
            new ForecastMethodInfo
            {
                Key = ArpsHarmonic,
                Title = "Арпс гармонический",
                Description = "Частный случай b = 1: q = q0 / (1 + Di·t). Медленное падение."
            },
            new ForecastMethodInfo
            {
                Key = ArpsExp,
                Title = "Арпс экспоненциальный",
                Description = "q = q0·e^(−Dt), b = 0. Гранично-доминирующий режим, консервативный EUR."
            },
            new ForecastMethodInfo
            {
                Key = Duong,
                Title = "Дуонг",
                Description = "Эмпирическая модель длинного линейного притока (SPE 137748), для трещиноватых и низкопроницаемых коллекторов."
            },
            new ForecastMethodInfo
            {
                Key = Fetkovich,
                Title = "Феткович",
                Description = "Типовые кривые: истощение закрытого пласта при постоянном забойном давлении (SPE 4629). Pзаб, k и скин считаются по замерам, Дарси и PVT, если их не загрузили."
            },
            new ForecastMethodInfo
            {
                Key = Blasingame,
                Title = "Блазингейм",
                Description = "Нормированный дебит q/Δp от материального времени Qнак/q. Учитывает переменный режим. Те же расчётные Pзаб, k и скин."
            },
            new ForecastMethodInfo
            {
                Key = Base,
                Title = "Расчётная линия",
                Description = "Продолжение ретроспективной прямой q = kx + b на горизонт прогноза."
            },
            new ForecastMethodInfo
            {
                Key = MovingAverage,
                Title = "Скользящее среднее",
                Description = "Константа равна среднему за последние N суток истории."
            },
            new ForecastMethodInfo
            {
                Key = Trend,
                Title = "Линейный тренд",
                Description = "Прямая МНК. На длинном горизонте линия может упереться в ноль."
            }
        };

        public static bool IsKnown(string? key) =>
            key == Arps || All.Any(item => item.Key == key);

        public static string Normalize(string key) =>
            key == Arps ? ArpsExp : key;

        public static ForecastMethodInfo Resolve(string key)
        {
            key = Normalize(key);
            return All.First(item => item.Key == key);
        }
    }

    public sealed class ForecastPoint
    {
        public DateTime Date { get; init; }
        public double? Fact { get; init; }
        public bool IsForecast { get; init; }
        public Dictionary<string, double> Values { get; init; } = new();
        public double? P10 { get; init; }
        public double? P50 { get; init; }
        public double? P90 { get; init; }
    }

    public sealed class ForecastMethodResult
    {
        public string Key { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public double Mae { get; init; }
        public string Formula { get; init; } = string.Empty;
        public double? Eur { get; init; }
        public double? DeclineD { get; init; }
        public double? B { get; init; }
        public double? EurP10 { get; init; }
        public double? EurP50 { get; init; }
        public double? EurP90 { get; init; }
        public bool Reliable { get; init; } = true;
    }

    public sealed class ForecastBundle
    {
        public IReadOnlyList<ForecastPoint> Points { get; init; } = Array.Empty<ForecastPoint>();
        public IReadOnlyList<ForecastMethodResult> Methods { get; init; } = Array.Empty<ForecastMethodResult>();
        public string? BestKey { get; init; }
        public string? Notice { get; init; }
        public string? Advice { get; init; }
    }

    public static class ForecastCalculator
    {
        public static ForecastBundle Build(
            IReadOnlyList<RetrospectiveDayRow> history,
            string parameterKey,
            double slope,
            double intercept,
            DateTime periodEnd,
            int horizonDays,
            int movingAverageWindow,
            IReadOnlyList<string> methodKeys,
            double terminalDeclinePerYear = 0.08,
            GTM.Services.ReservoirContext? reservoir = null)
        {
            var days = history
                .Where(row => row.Parameters.TryGetValue(parameterKey, out var value) && value.HasFact)
                .OrderBy(row => row.Date)
                .ToList();
            if (days.Count == 0)
            {
                return new ForecastBundle { Notice = "В выбранном периоде нет фактических замеров по этому параметру." };
            }

            horizonDays = Math.Clamp(horizonDays, 1, 365);
            movingAverageWindow = Math.Clamp(movingAverageWindow, 2, 60);
            var keys = methodKeys
                .Where(ForecastMethods.IsKnown)
                .Select(ForecastMethods.Normalize)
                .Distinct()
                .ToList();
            if (keys.Count == 0)
                keys.Add(ForecastMethods.ArpsModified);
            terminalDeclinePerYear = Math.Clamp(terminalDeclinePerYear, 0.01, 0.5);

            var origin = days[0].Date.Date;
            var futureDates = Enumerable.Range(1, horizonDays)
                .Select(offset => periodEnd.Date.AddDays(offset))
                .ToList();

            var series = new Dictionary<string, double[]>();
            var descriptions = new List<ForecastMethodResult>();
            double[]? bandP10 = null;
            double[]? bandP50 = null;
            double[]? bandP90 = null;

            var lastFact = days[^1].Parameters[parameterKey].Fact;
            var rateLike = parameterKey is "OilRate" or "LiquidRate" or "GasRate" or "WaterRate" or "DailyOilRate" or "DailyGasRate";

            foreach (var key in keys)
            {
                var built = key switch
                {
                    ForecastMethods.Base => FromBase(days, parameterKey, futureDates, slope, intercept),
                    ForecastMethods.MovingAverage => FromMovingAverage(days, parameterKey, futureDates, movingAverageWindow),
                    ForecastMethods.Trend => FromTrend(days, parameterKey, futureDates, origin),
                    ForecastMethods.ArpsHyp => FromArpsHyperbolic(days, parameterKey, futureDates, origin),
                    ForecastMethods.ArpsHarmonic => FromArpsHarmonic(days, parameterKey, futureDates, origin),
                    ForecastMethods.ArpsModified => FromModifiedArps(days, parameterKey, futureDates, origin, terminalDeclinePerYear),
                    ForecastMethods.Duong => FromDuong(days, parameterKey, futureDates, origin),
                    ForecastMethods.Fetkovich => FromTypeCurve(days, parameterKey, futureDates, origin, reservoir, fetkovich: true),
                    ForecastMethods.Blasingame => FromTypeCurve(days, parameterKey, futureDates, origin, reservoir, fetkovich: false),
                    _ => FromArpsExponential(days, parameterKey, futureDates, origin)
                };

                var anchored = false;
                var future = built.Future;
                if (rateLike)
                    future = AnchorFuture(built.Future, lastFact, out anchored);
                var eur = Round(future.Sum());
                series[key] = built.HistoryFit.Concat(future).ToArray();
                var reliable = !rateLike || IsContinuation(lastFact, future);
                descriptions.Add(new ForecastMethodResult
                {
                    Key = key,
                    Title = ForecastMethods.Resolve(key).Title,
                    Mae = Mae(days, parameterKey, built.HistoryFit),
                    Formula = built.Formula + (anchored ? " Прогноз привязан к последнему замеру." : ""),
                    Eur = eur,
                    DeclineD = built.DeclineD,
                    B = built.B,
                    EurP10 = built.EurP10,
                    EurP50 = built.EurP50,
                    EurP90 = built.EurP90,
                    Reliable = reliable
                });

                if (built.FutureP10 != null && built.FutureP50 != null && built.FutureP90 != null)
                {
                    bandP10 = built.HistoryFit.Concat(built.FutureP10).ToArray();
                    bandP50 = built.HistoryFit.Concat(built.FutureP50).ToArray();
                    bandP90 = built.HistoryFit.Concat(built.FutureP90).ToArray();
                }
            }

            var pool = descriptions.Where(item => item.Reliable).ToList();
            if (pool.Count == 0)
                pool = descriptions;
            var best = pool.OrderBy(item => item.Mae).First();
            var advice = DescribeAdvice(best, descriptions, lastFact, parameterKey);
            var points = new List<ForecastPoint>();
            for (var i = 0; i < days.Count; i++)
            {
                points.Add(new ForecastPoint
                {
                    Date = days[i].Date,
                    Fact = days[i].Parameters[parameterKey].Fact,
                    IsForecast = false,
                    Values = keys.ToDictionary(key => key, key => series[key][i]),
                    P10 = bandP10?[i],
                    P50 = bandP50?[i],
                    P90 = bandP90?[i]
                });
            }

            for (var i = 0; i < futureDates.Count; i++)
            {
                var index = days.Count + i;
                points.Add(new ForecastPoint
                {
                    Date = futureDates[i],
                    Fact = null,
                    IsForecast = true,
                    Values = keys.ToDictionary(key => key, key => series[key][index]),
                    P10 = bandP10?[index],
                    P50 = bandP50?[index],
                    P90 = bandP90?[index]
                });
            }

            return new ForecastBundle
            {
                Points = points,
                Methods = descriptions,
                BestKey = best.Key,
                Advice = advice
            };
        }

        private static double[] AnchorFuture(double[] future, double lastFact, out bool anchored)
        {
            anchored = false;
            if (future.Length == 0 || lastFact <= 0.2)
                return future;
            var start = future[0];
            if (start >= lastFact * 0.55 && start <= lastFact * 1.7)
                return future;

            anchored = true;
            if (start < lastFact * 0.55)
            {
                const double di = 0.006;
                return Enumerable.Range(1, future.Length)
                    .Select(day => Round(lastFact * Math.Exp(-di * day)))
                    .ToArray();
            }

            var ratio = lastFact / Math.Max(start, 1e-6);
            return future.Select(value => Round(Math.Max(0, value * ratio))).ToArray();
        }

        private static bool IsContinuation(double lastFact, IReadOnlyList<double> future)
        {
            if (future.Count == 0)
                return false;
            if (lastFact <= 0.2)
                return future[0] >= 0;
            var average = future.Average();
            return future[0] >= lastFact * 0.45 && average >= lastFact * 0.12;
        }

        private static string DescribeAdvice(
            ForecastMethodResult best,
            IReadOnlyList<ForecastMethodResult> all,
            double lastFact,
            string parameterKey)
        {
            var dropped = all.Where(item => !item.Reliable).Select(item => item.Title).ToList();
            var tail = dropped.Count == 0
                ? ""
                : " Не беру: " + string.Join(", ", dropped) + " — прогноз обрывается относительно последнего замера.";
            if (!best.Reliable)
            {
                return $"Последний замер {lastFact:0.##}. Ни один метод его не продолжает, зелёная карточка по MAE здесь не решение.{tail}";
            }

            var stock = StockUnit(parameterKey);
            return $"Для решения: «{best.Title}». Линия продолжается от последнего замера {lastFact:0.##}, среди таких методов у неё меньший MAE ({best.Mae:0.##}). Накоплено за горизонт {best.Eur:0.##} {stock}.{tail}";
        }

        public static string StockUnit(string parameterKey) => parameterKey switch
        {
            "OilRate" or "DailyOilRate" => "т",
            "LiquidRate" or "WaterRate" => "м³",
            "GasRate" or "DailyGasRate" => "тыс. м³",
            "BHP" or "WHP" or "ReservoirPressure" => "атм·сут",
            _ => ""
        };

        public static string StockFromUnit(string? rateUnit)
        {
            if (string.IsNullOrWhiteSpace(rateUnit))
                return string.Empty;
            var slash = rateUnit.IndexOf('/');
            return slash > 0 ? rateUnit[..slash].Trim() : rateUnit + "·сут";
        }

        private sealed class MethodBuild
        {
            public double[] HistoryFit { get; init; } = Array.Empty<double>();
            public double[] Future { get; init; } = Array.Empty<double>();
            public double[]? FutureP10 { get; init; }
            public double[]? FutureP50 { get; init; }
            public double[]? FutureP90 { get; init; }
            public string Formula { get; init; } = string.Empty;
            public double? Eur { get; init; }
            public double? DeclineD { get; init; }
            public double? B { get; init; }
            public double? EurP10 { get; init; }
            public double? EurP50 { get; init; }
            public double? EurP90 { get; init; }
        }

        private static MethodBuild FromBase(
            IReadOnlyList<RetrospectiveDayRow> days,
            string parameterKey,
            IReadOnlyList<DateTime> future,
            double slope,
            double intercept)
        {
            var nextIndex = days.Count == 0 ? 0 : days.Max(day => day.DayIndex) + 1;
            double At(int x) => Round(Math.Max(0, intercept + slope * x));
            var futureVals = Enumerable.Range(0, future.Count).Select(offset => At(nextIndex + offset)).ToArray();
            return new MethodBuild
            {
                HistoryFit = days.Select(day => day.Parameters[parameterKey].Calculated).ToArray(),
                Future = futureVals,
                Formula = $"y = {slope:0.0000}·x + {intercept:0.00}",
                Eur = Round(futureVals.Sum())
            };
        }

        private static MethodBuild FromMovingAverage(
            IReadOnlyList<RetrospectiveDayRow> days,
            string parameterKey,
            IReadOnlyList<DateTime> future,
            int window)
        {
            var take = Math.Min(window, days.Count);
            var level = Round(days.TakeLast(take).Average(row => row.Parameters[parameterKey].Fact));
            var futureVals = Enumerable.Repeat(level, future.Count).ToArray();
            return new MethodBuild
            {
                HistoryFit = Enumerable.Repeat(level, days.Count).ToArray(),
                Future = futureVals,
                Formula = $"y = среднее последних {take} сут = {level:0.00}",
                Eur = Round(futureVals.Sum())
            };
        }

        private static MethodBuild FromTrend(
            IReadOnlyList<RetrospectiveDayRow> days,
            string parameterKey,
            IReadOnlyList<DateTime> future,
            DateTime origin)
        {
            var x = days.Select(row => (row.Date.Date - origin).TotalDays).ToArray();
            var y = days.Select(row => row.Parameters[parameterKey].Fact).ToArray();
            var (b0, b1) = Fit(x, y);
            double At(double t) => Round(Math.Max(0, b0 + b1 * t));
            var futureVals = future.Select(date => At((date.Date - origin).TotalDays)).ToArray();
            return new MethodBuild
            {
                HistoryFit = x.Select(At).ToArray(),
                Future = futureVals,
                Formula = $"y = {Round(b0):0.00} {(b1 >= 0 ? "+" : "−")} {Math.Abs(Round(b1)):0.00}·t, не ниже 0",
                Eur = Round(futureVals.Sum())
            };
        }

        private static MethodBuild FromArpsExponential(
            IReadOnlyList<RetrospectiveDayRow> days,
            string parameterKey,
            IReadOnlyList<DateTime> future,
            DateTime origin)
        {
            var positives = days.Where(row => row.Parameters[parameterKey].Fact > 0).ToList();
            if (positives.Count < 2)
            {
                var level = Round(positives.LastOrDefault()?.Parameters[parameterKey].Fact ?? days.Last().Parameters[parameterKey].Fact);
                var flat = Enumerable.Repeat(level, future.Count).ToArray();
                return new MethodBuild
                {
                    HistoryFit = Enumerable.Repeat(level, days.Count).ToArray(),
                    Future = flat,
                    Formula = "мало положительных точек, удержано последнее значение",
                    Eur = Round(flat.Sum())
                };
            }

            var x = positives.Select(row => (row.Date.Date - origin).TotalDays).ToArray();
            var y = positives.Select(row => Math.Log(row.Parameters[parameterKey].Fact)).ToArray();
            var (intercept, slope) = Fit(x, y);
            var q0 = Math.Exp(intercept);
            var decline = Math.Max(0, -slope);
            var residualStd = ResidualStd(x, y, intercept, slope);
            double At(double t, double d) => Round(Math.Max(0, q0 * Math.Exp(-d * t)));

            var futureP50 = future.Select(date => At((date.Date - origin).TotalDays, decline)).ToArray();
            var futureP10 = future.Select(date => At((date.Date - origin).TotalDays, Math.Max(0, decline - residualStd))).ToArray();
            var futureP90 = future.Select(date => At((date.Date - origin).TotalDays, decline + residualStd)).ToArray();

            return new MethodBuild
            {
                HistoryFit = days.Select(row => At((row.Date.Date - origin).TotalDays, decline)).ToArray(),
                Future = futureP50,
                FutureP10 = futureP10,
                FutureP50 = futureP50,
                FutureP90 = futureP90,
                Formula = $"y = {Round(q0):0.00}·e^(−{Round(decline):0.0000}·t)",
                Eur = Round(futureP50.Sum()),
                EurP10 = Round(futureP10.Sum()),
                EurP50 = Round(futureP50.Sum()),
                EurP90 = Round(futureP90.Sum()),
                DeclineD = Round(decline, 6),
                B = 0
            };
        }

        private static MethodBuild FromArpsHyperbolic(
            IReadOnlyList<RetrospectiveDayRow> days,
            string parameterKey,
            IReadOnlyList<DateTime> future,
            DateTime origin)
        {
            var positives = days.Where(row => row.Parameters[parameterKey].Fact > 0).ToList();
            if (positives.Count < 3)
                return FromArpsExponential(days, parameterKey, future, origin);

            var t = positives.Select(row => (row.Date.Date - origin).TotalDays).ToArray();
            var q = positives.Select(row => row.Parameters[parameterKey].Fact).ToArray();
            var q0 = q[0];
            var bestB = 0.5;
            var bestD = 0.001;
            var bestErr = double.MaxValue;

            for (var b = 0.1; b <= 2.0001; b += 0.1)
            {
                for (var d = 0.0001; d <= 0.05; d *= 1.35)
                {
                    var err = 0d;
                    for (var i = 0; i < t.Length; i++)
                    {
                        var pred = Hyperbolic(q0, d, b, t[i]);
                        err += Math.Abs(pred - q[i]);
                    }

                    if (err < bestErr)
                    {
                        bestErr = err;
                        bestB = b;
                        bestD = d;
                    }
                }
            }

            double At(double time, double d, double b) => Round(Math.Max(0, Hyperbolic(q0, d, b, time)));
            var sigma = Math.Max(bestD * 0.25, 1e-5);
            var futureP50 = future.Select(date => At((date.Date - origin).TotalDays, bestD, bestB)).ToArray();
            var futureP10 = future.Select(date => At((date.Date - origin).TotalDays, Math.Max(1e-6, bestD - sigma), bestB)).ToArray();
            var futureP90 = future.Select(date => At((date.Date - origin).TotalDays, bestD + sigma, bestB)).ToArray();

            return new MethodBuild
            {
                HistoryFit = days.Select(row => At((row.Date.Date - origin).TotalDays, bestD, bestB)).ToArray(),
                Future = futureP50,
                FutureP10 = futureP10,
                FutureP50 = futureP50,
                FutureP90 = futureP90,
                Formula = $"y = {Round(q0):0.00}·(1+{Round(bestB):0.00}·{Round(bestD, 5):0.00000}·t)^(-1/{Round(bestB):0.00})",
                Eur = Round(futureP50.Sum()),
                EurP10 = Round(futureP10.Sum()),
                EurP50 = Round(futureP50.Sum()),
                EurP90 = Round(futureP90.Sum()),
                DeclineD = Round(bestD, 6),
                B = Round(bestB, 2)
            };
        }

        private static double Hyperbolic(double q0, double d, double b, double t)
        {
            if (b <= 1e-6)
                return q0 * Math.Exp(-d * t);
            return q0 * Math.Pow(1 + b * d * t, -1d / b);
        }

        private static MethodBuild FromArpsHarmonic(
            IReadOnlyList<RetrospectiveDayRow> days,
            string parameterKey,
            IReadOnlyList<DateTime> future,
            DateTime origin)
        {
            var positives = days.Where(row => row.Parameters[parameterKey].Fact > 0).ToList();
            if (positives.Count < 3)
                return FromArpsExponential(days, parameterKey, future, origin);

            var q0 = positives[0].Parameters[parameterKey].Fact;
            var t = positives.Select(row => Math.Max(0, (row.Date.Date - origin).TotalDays)).ToArray();
            var q = positives.Select(row => row.Parameters[parameterKey].Fact).ToArray();
            var bestD = 0.01;
            var bestErr = double.MaxValue;
            for (var d = 0.0002; d <= 0.08; d *= 1.25)
            {
                var err = 0d;
                for (var i = 0; i < t.Length; i++)
                    err += Math.Abs(q0 / (1 + d * t[i]) - q[i]);
                if (err < bestErr)
                {
                    bestErr = err;
                    bestD = d;
                }
            }

            double At(double time, double d) => Round(Math.Max(0, q0 / (1 + d * Math.Max(0, time))));
            var futureP50 = future.Select(date => At((date.Date - origin).TotalDays, bestD)).ToArray();
            var futureP10 = future.Select(date => At((date.Date - origin).TotalDays, Math.Max(1e-6, bestD * 0.75))).ToArray();
            var futureP90 = future.Select(date => At((date.Date - origin).TotalDays, bestD * 1.25)).ToArray();
            return new MethodBuild
            {
                HistoryFit = days.Select(row => At((row.Date.Date - origin).TotalDays, bestD)).ToArray(),
                Future = futureP50,
                FutureP10 = futureP10,
                FutureP50 = futureP50,
                FutureP90 = futureP90,
                Formula = $"y = {Round(q0):0.00} / (1 + {Round(bestD, 5):0.00000}·t), b = 1",
                Eur = Round(futureP50.Sum()),
                EurP10 = Round(futureP10.Sum()),
                EurP50 = Round(futureP50.Sum()),
                EurP90 = Round(futureP90.Sum()),
                DeclineD = Round(bestD, 6),
                B = 1
            };
        }

        private static MethodBuild FromModifiedArps(
            IReadOnlyList<RetrospectiveDayRow> days,
            string parameterKey,
            IReadOnlyList<DateTime> future,
            DateTime origin,
            double terminalDeclinePerYear)
        {
            var hyperbolic = FromArpsHyperbolic(days, parameterKey, future, origin);
            var b = hyperbolic.B ?? 0.5;
            var di = hyperbolic.DeclineD ?? 0.01;
            if (b <= 0.05 || di <= 0)
                return hyperbolic;

            var dMin = terminalDeclinePerYear / 365d;
            var switchTime = (di / dMin - 1) / (b * di);
            if (switchTime < 1)
                return hyperbolic;

            double Hyper(double time) => Round(Math.Max(0, Hyperbolic(
                days.First(row => row.Parameters[parameterKey].Fact > 0).Parameters[parameterKey].Fact,
                di, b, Math.Max(0, time))));

            double At(double time)
            {
                if (time <= switchTime)
                    return Hyper(time);
                var qSwitch = Hyper(switchTime);
                return Round(Math.Max(0, qSwitch * Math.Exp(-dMin * (time - switchTime))));
            }

            var futureVals = future.Select(date => At((date.Date - origin).TotalDays)).ToArray();
            return new MethodBuild
            {
                HistoryFit = days.Select(row => At((row.Date.Date - origin).TotalDays)).ToArray(),
                Future = futureVals,
                FutureP10 = hyperbolic.FutureP10,
                FutureP50 = futureVals,
                FutureP90 = hyperbolic.FutureP90,
                Formula = $"гипербола b={b:0.00}, Di={di:0.00000} до Dmin={terminalDeclinePerYear:0%}/год, далее экспонента",
                Eur = Round(futureVals.Sum()),
                EurP10 = hyperbolic.EurP10,
                EurP50 = Round(futureVals.Sum()),
                EurP90 = hyperbolic.EurP90,
                DeclineD = di,
                B = b
            };
        }

        private static MethodBuild FromDuong(
            IReadOnlyList<RetrospectiveDayRow> days,
            string parameterKey,
            IReadOnlyList<DateTime> future,
            DateTime origin)
        {
            var positives = days.Where(row => row.Parameters[parameterKey].Fact > 0).ToList();
            if (positives.Count < 5)
                return FromArpsExponential(days, parameterKey, future, origin);

            var bestM = 1.2;
            var bestA = 0.1;
            var bestErr = double.MaxValue;
            double bestQi = positives[0].Parameters[parameterKey].Fact;
            foreach (var m in new[] { 1.05, 1.15, 1.3, 1.5, 1.7 })
            {
                var x = new List<double>();
                var y = new List<double>();
                foreach (var row in positives)
                {
                    var time = Math.Max(1, (row.Date.Date - origin).TotalDays + 1);
                    var fact = row.Parameters[parameterKey].Fact;
                    x.Add((Math.Pow(time, 1 - m) - 1) / (1 - m));
                    y.Add(Math.Log(fact) + m * Math.Log(time));
                }

                var (intercept, slope) = Fit(x, y);
                var err = 0d;
                for (var i = 0; i < x.Count; i++)
                    err += Math.Abs(intercept + slope * x[i] - y[i]);
                if (err < bestErr)
                {
                    bestErr = err;
                    bestM = m;
                    bestA = slope;
                    bestQi = Math.Exp(intercept);
                }
            }

            double At(double rawTime)
            {
                var time = Math.Max(1, rawTime + 1);
                var value = bestQi * Math.Pow(time, -bestM) * Math.Exp(bestA / (1 - bestM) * (Math.Pow(time, 1 - bestM) - 1));
                if (double.IsNaN(value) || double.IsInfinity(value))
                    value = 0;
                return Round(Math.Max(0, value));
            }

            var futureVals = future.Select(date => At((date.Date - origin).TotalDays)).ToArray();
            return new MethodBuild
            {
                HistoryFit = days.Select(row => At((row.Date.Date - origin).TotalDays)).ToArray(),
                Future = futureVals,
                Formula = $"Дуонг: q1={Round(bestQi):0.00}, m={bestM:0.00}, a={Round(bestA, 4):0.0000}",
                Eur = Round(futureVals.Sum()),
                DeclineD = bestM,
                B = bestA
            };
        }

        private static MethodBuild FromTypeCurve(
            IReadOnlyList<RetrospectiveDayRow> days,
            string parameterKey,
            IReadOnlyList<DateTime> future,
            DateTime origin,
            GTM.Services.ReservoirContext? reservoir,
            bool fetkovich)
        {
            var rates = days.Select(row => row.Parameters[parameterKey].Fact).ToList();
            var rock = reservoir ?? GTM.Services.FetkovichBlasingame.Estimate(Array.Empty<Measurement>(), null, null, 1);
            GTM.Services.TypeCurveSeries series;
            if (fetkovich)
            {
                var historyOffsets = days.Select(row => (row.Date.Date - origin).TotalDays).ToList();
                var futureOffsets = future.Select(date => (date.Date - origin).TotalDays).ToList();
                series = GTM.Services.FetkovichBlasingame.Fetkovich(rates, historyOffsets, futureOffsets, rock);
            }
            else
            {
                series = GTM.Services.FetkovichBlasingame.Blasingame(rates, future.Count, rock);
            }

            return new MethodBuild
            {
                HistoryFit = series.History,
                Future = series.Future,
                Formula = series.Formula,
                Eur = Round(series.Future.Sum()),
                DeclineD = series.DeclinePerDay,
                B = rock.Skin
            };
        }

        private static (double Intercept, double Slope) Fit(IReadOnlyList<double> x, IReadOnlyList<double> y)
        {
            var meanX = x.Average();
            var meanY = y.Average();
            var numerator = 0d;
            var denominator = 0d;
            for (var i = 0; i < x.Count; i++)
            {
                var dx = x[i] - meanX;
                numerator += dx * (y[i] - meanY);
                denominator += dx * dx;
            }

            var slope = denominator == 0 ? 0 : numerator / denominator;
            return (meanY - slope * meanX, slope);
        }

        private static double ResidualStd(IReadOnlyList<double> x, IReadOnlyList<double> y, double intercept, double slope)
        {
            if (x.Count < 3)
                return Math.Abs(slope) * 0.2;
            var sum = 0d;
            for (var i = 0; i < x.Count; i++)
            {
                var pred = intercept + slope * x[i];
                sum += Math.Pow(y[i] - pred, 2);
            }

            return Math.Sqrt(sum / (x.Count - 2));
        }

        private static double Mae(IReadOnlyList<RetrospectiveDayRow> days, string parameterKey, IReadOnlyList<double> fit)
        {
            var used = days
                .Select((row, index) => (Fact: row.Parameters[parameterKey].Fact, Fit: fit[index]))
                .ToList();

            if (used.Count == 0)
                return 0;

            return Round(used.Average(item => Math.Abs(item.Fact - item.Fit)));
        }

        private static double Round(double value, int digits = 2) =>
            Math.Round(value, digits, MidpointRounding.AwayFromZero);
    }
}

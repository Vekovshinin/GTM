using GTM.Models;
using GTM.ViewModels;

namespace GTM.Services
{
    public static class ReportInsightBuilder
    {
        public static ReportInsightDocument Build(
            ActualizationReportData report,
            IReadOnlyList<Well> network,
            string? fieldName)
        {
            var retro = report.Retro;
            var plastRetro = report.PlastRetro;
            var hasWell = retro.IsSuccess && retro.Days.Count > 0;
            var hasPlast = plastRetro.IsSuccess && plastRetro.Days.Count > 0;
            if (!hasWell && !hasPlast)
            {
                return new ReportInsightDocument
                {
                    ExecutiveSummary = "Недостаточно данных для формирования аналитических выводов."
                };
            }

            var oil = hasWell ? retro.Line("OilRate") : null;
            var liquid = hasWell ? retro.Line("LiquidRate") : null;
            var water = hasWell ? retro.Line("WaterRate") : null;
            var bhp = hasWell ? retro.Line("BHP") : null;
            var periodDays = hasWell
                ? Math.Max(1, (retro.AsOfDate.Date - retro.WindowStart.Date).Days + 1)
                : Math.Max(1, (plastRetro.AsOfDate.Date - plastRetro.WindowStart.Date).Days + 1);
            var measuredDays = hasWell
                ? retro.Days.Count(day => day.HasMeasurement)
                : plastRetro.Days.Count(day => day.HasMeasurement);
            var totalAnomalies = (hasWell ? retro.Lines.Sum(line => line.AnomalyDayCount) : 0)
                                 + (hasPlast ? plastRetro.Lines.Sum(line => line.AnomalyDayCount) : 0);
            var oilAnomalies = oil?.AnomalyDayCount ?? 0;
            var anomalyShare = measuredDays == 0 || !hasWell ? 0 : 100.0 * oilAnomalies / measuredDays;

            var anomalies = new List<AnomalyFinding>();
            if (hasWell)
                anomalies.AddRange(CollectAnomalies(retro));
            if (hasPlast)
                anomalies.AddRange(CollectAnomalies(plastRetro));
            anomalies = anomalies
                .OrderByDescending(item => Math.Abs(item.DeviationPercent))
                .ThenBy(item => item.Date)
                .ToList();

            var wellJudgments = hasWell
                ? BuildWellJudgments(retro, oil, liquid, water, bhp, measuredDays, periodDays, anomalyShare)
                : new List<string> { "Ретроспектива скважины в отчёт не включена (нет расчёта за период)." };
            var fieldJudgments = BuildFieldJudgments(
                network, fieldName,
                hasWell ? retro.WindowStart : plastRetro.WindowStart,
                hasWell ? retro.AsOfDate : plastRetro.AsOfDate,
                report.WellTitle);
            var plastJudgments = BuildPlastJudgments(report);
            var forecastConclusions = BuildForecastConclusions(report);
            forecastConclusions.AddRange(BuildPlastForecastConclusions(report));
            var recommendations = BuildRecommendations(oil, water, bhp, anomalyShare, anomalies, forecastConclusions.Count > 0);
            recommendations.AddRange(BuildPlastRecommendations(report));

            var oilTrend = DescribeSlope(oil?.Slope ?? 0, "т/сут");
            var plastName = report.Plast == null
                ? "—"
                : (string.IsNullOrWhiteSpace(report.Plast.Name) ? report.Plast.Id : report.Plast.Name);
            var summary = hasWell
                ? $"По скважине {report.WellTitle} за период {report.PeriodFrom:dd.MM.yyyy}—{report.PeriodTo:dd.MM.yyyy} " +
                  $"обработано {measuredDays} сут с замерами из {periodDays} календарных. " +
                  $"Тренд дебита нефти: {oilTrend}. "
                : $"Период актуальности модели {report.PeriodFrom:dd.MM.yyyy}—{report.PeriodTo:dd.MM.yyyy}. ";
            summary +=
                $"Выявлено {totalAnomalies} аномальных точек (порог |δ| > {RetrospectiveCalculator.AnomalyThresholdPercent:0} %). " +
                (hasPlast
                    ? $"Состояние пласта «{plastName}» учтено: остаточные запасы и срок истощения оценены на дату актуальности. "
                    : "") +
                (string.IsNullOrWhiteSpace(fieldName)
                    ? "Оценка месторождения построена по фонду скважин модели."
                    : $"Месторождение: {fieldName}.");

            return new ReportInsightDocument
            {
                ExecutiveSummary = summary,
                WellJudgments = wellJudgments,
                FieldJudgments = fieldJudgments,
                PlastJudgments = plastJudgments,
                Anomalies = anomalies,
                ForecastConclusions = forecastConclusions,
                Recommendations = recommendations.Distinct().ToList(),
                Charts = ReportChartFactory.Build(report)
            };
        }

        private static List<string> BuildPlastJudgments(ActualizationReportData report)
        {
            var items = new List<string>();
            var plast = report.Plast;
            var life = report.PlastLife;
            var retro = report.PlastRetro;
            if (plast == null && !retro.IsSuccess)
            {
                items.Add("Данные по пласту отсутствуют — загрузите plasts.csv и историю добычи скважин.");
                return items;
            }

            if (plast != null)
            {
                var title = string.IsNullOrWhiteSpace(plast.Name) ? plast.Id : $"{plast.Name} ({plast.Id})";
                items.Add(
                    $"Пласт {title}, флюид: {plast.FluidType}. " +
                    $"Pпл нач. {plast.InitialPressure:0.0} → тек. {plast.CurrentPressure:0.0} атм, " +
                    $"m = {plast.Porosity:0.000}, k = {plast.Permeability:0.0} мД.");
                items.Add(
                    $"Запасы нефти: начальные {plast.InitialOilReserves:0.00} тыс. т, остаточные {plast.RemainingOilReserves:0.00} тыс. т. " +
                    $"Газ: начальные {plast.InitialGasReserves:0.00} млн м³, остаточные {plast.RemainingGasReserves:0.00} млн м³.");
                if (plast.Area > 0 && plast.Thickness > 0)
                    items.Add($"Геометрия: площадь {plast.Area:0.0} тыс. м², мощность {plast.Thickness:0.0} м, So = {plast.OilSaturation:0.00}, Sg = {plast.GasSaturation:0.00}.");
            }

            if (life != null)
                items.Add(life.Summary);

            if (retro is { IsSuccess: true, Days.Count: > 0 })
            {
                var pressure = retro.Line("ReservoirPressure");
                var remainOil = retro.Line("RemainingOil");
                var waterCut = retro.Line("WaterCut");
                if (pressure is { IsReady: true })
                    items.Add($"Тренд пластового давления: k = {pressure.Slope:0.0000} атм/сут, среднее {pressure.AverageActual:0.00} атм.");
                if (remainOil is { IsReady: true })
                    items.Add(
                        remainOil.Slope < -0.001
                            ? $"Остаточные запасы нефти снижаются (~{remainOil.Slope:0.0000} тыс. т/сут) — пласт активно отрабатывается."
                            : $"Остаточные запасы нефти меняются слабо (k = {remainOil.Slope:0.0000}).");
                if (waterCut is { IsReady: true, AverageActual: not null })
                    items.Add(
                        waterCut.AverageActual >= 60
                            ? $"Средняя обводнённость пласта ~{waterCut.AverageActual:0.0} % — поздняя стадия обводнения."
                            : $"Средняя обводнённость пласта ~{waterCut.AverageActual:0.0} %.");
            }

            return items;
        }

        private static List<string> BuildPlastForecastConclusions(ActualizationReportData report)
        {
            var items = new List<string>();
            if (report.PlastForecasts.TryGetValue("RemainingOil", out var oil) && oil.Methods.Count > 0)
            {
                var best = oil.Methods.FirstOrDefault(method => method.Key == oil.BestKey)
                           ?? oil.Methods.OrderBy(method => method.Mae).First();
                var last = oil.Points.LastOrDefault(point => point.IsForecast);
                if (last != null && last.Values.TryGetValue(best.Key, out var end))
                    items.Add($"Прогноз остаточных запасов нефти («{best.Title}»): к концу горизонта ~{end:0.00} тыс. т (MAE = {best.Mae:0.00}).");
            }

            if (report.PlastForecasts.TryGetValue("ReservoirPressure", out var pressure) && pressure.Methods.Count > 0)
            {
                var best = pressure.Methods.FirstOrDefault(method => method.Key == pressure.BestKey)
                           ?? pressure.Methods.OrderBy(method => method.Mae).First();
                var last = pressure.Points.LastOrDefault(point => point.IsForecast);
                if (last != null && last.Values.TryGetValue(best.Key, out var end))
                    items.Add($"Прогноз пластового давления: ~{end:0.00} атм на горизонте ({best.Title}).");
            }

            if (report.PlastLife?.OilLifeDays is > 0)
                items.Add(
                    $"Оценка обеспеченности запасами нефти при текущем отборе: ~{report.PlastLife.OilLifeDays:0} сут " +
                    $"(~{report.PlastLife.OilLifeDays / 365.0:0.0} лет).");

            return items;
        }

        private static List<string> BuildPlastRecommendations(ActualizationReportData report)
        {
            var items = new List<string>();
            var life = report.PlastLife;
            if (life?.OilLifeDays is > 0 and < 365)
                items.Add("Остаточных запасов нефти при текущем темпе отбора хватит менее чем на год — пересмотреть план добычи и кандидатов ГТМ.");
            if (life is { RecoveryFactorOil: >= 35 })
                items.Add("КИН уже высокий — акцент на интенсификацию слабодренируемых зон и контроль обводнения.");
            var water = report.PlastRetro.Line("WaterCut");
            if (water is { Slope: > 0.05 })
                items.Add("Рост обводнённости пласта: проверить работу нагнетательного фонда и изоляционные мероприятия.");
            return items;
        }

        private static IReadOnlyList<AnomalyFinding> CollectAnomalies(RetrospectiveAnalysisResult retro)
        {
            var list = new List<AnomalyFinding>();
            foreach (var day in retro.Days)
            {
                foreach (var line in retro.Lines)
                {
                    if (!day.Parameters.TryGetValue(line.Key, out var value) || !value.IsAnomaly || !value.HasFact)
                        continue;

                    var abs = Math.Abs(value.RelativeDeviationPercent);
                    var severity = abs >= 25 ? "high" : "moderate";
                    var direction = value.RelativeDeviationPercent > 0 ? "выше" : "ниже";
                    var meaning = line.Key switch
                    {
                        "OilRate" => value.RelativeDeviationPercent > 0
                            ? "возможен кратковременный рост продуктивности или ошибка замера дебита нефти"
                            : "признак снижения продуктивности, влияния обводнения или технологического ограничения",
                        "WaterRate" => value.RelativeDeviationPercent > 0
                            ? "вероятный рост обводнённости / прорыва воды"
                            : "снижение притока воды относительно тренда",
                        "LiquidRate" => value.RelativeDeviationPercent > 0
                            ? "рост суммарного притока жидкости"
                            : "снижение дебита жидкости относительно расчётной линии",
                        "BHP" => value.RelativeDeviationPercent > 0
                            ? "рост забойного давления (возможна остановка/ограничение отбора)"
                            : "просадка забойного давления (усиление депрессии)",
                        "WHP" => value.RelativeDeviationPercent > 0
                            ? "рост устьевого давления"
                            : "падение устьевого давления",
                        "GasRate" => value.RelativeDeviationPercent > 0
                            ? "всплеск газового фактора / дебита газа"
                            : "снижение газового дебита",
                        "Temperature" => "отклонение температуры от тренда — проверить датчик и режим работы",
                        _ => "отклонение от линейного тренда периода"
                    };

                    list.Add(new AnomalyFinding
                    {
                        Date = day.Date,
                        ParameterKey = line.Key,
                        ParameterTitle = line.Title,
                        Unit = line.Unit,
                        Fact = value.Fact,
                        Calculated = value.Calculated,
                        DeviationPercent = value.RelativeDeviationPercent,
                        Severity = severity,
                        Description =
                            $"{day.Date:dd.MM.yyyy}: {line.Title} факт {value.Fact:0.00} {line.Unit} " +
                            $"{direction} расчёта {value.Calculated:0.00} {line.Unit} на {abs:0.0} % " +
                            $"(δ = {value.RelativeDeviationPercent:+0.0;-0.0;0} %). Интерпретация: {meaning}."
                    });
                }
            }

            return list
                .OrderByDescending(item => Math.Abs(item.DeviationPercent))
                .ThenBy(item => item.Date)
                .ToList();
        }

        private static List<string> BuildWellJudgments(
            RetrospectiveAnalysisResult retro,
            ParameterLine? oil,
            ParameterLine? liquid,
            ParameterLine? water,
            ParameterLine? bhp,
            int measuredDays,
            int periodDays,
            double anomalyShare)
        {
            var items = new List<string>();
            if (oil is { IsReady: true })
            {
                var slopeWord = oil.Slope switch
                {
                    > 0.05 => "растёт",
                    < -0.05 => "снижается",
                    _ => "относительно стабилен"
                };
                items.Add(
                    $"Дебит нефти {slopeWord}: q = {oil.Slope:0.0000}·x + {oil.Intercept:0.00} т/сут " +
                    $"(x — день от начала периода). Средний факт {oil.AverageActual:0.00} т/сут.");
            }

            var waterCut = EstimateWaterCut(retro);
            if (waterCut.HasValue)
            {
                var level = waterCut.Value switch
                {
                    >= 70 => "высокая обводнённость — скважина работает в поздней стадии выработки",
                    >= 40 => "умеренная обводнённость, требуется контроль динамики воды",
                    _ => "низкая/умеренная доля воды в продукции"
                };
                items.Add($"Оценка обводнённости по средним дебитам воды и жидкости: ~{waterCut:0.0} %. Вывод: {level}.");
            }
            else if (water is { IsReady: true, AverageActual: not null })
            {
                items.Add($"Средний дебит воды {water.AverageActual:0.00} м³/сут; тренд k = {water.Slope:0.0000}.");
            }

            if (bhp is { IsReady: true })
            {
                var pressureWord = bhp.Slope switch
                {
                    > 0.2 => "растёт (ослабление депрессии или накопление)",
                    < -0.2 => "падает (увеличение депрессии / истощение)",
                    _ => "существенно не меняется"
                };
                items.Add(
                    $"Забойное давление {pressureWord}: средний уровень {bhp.AverageActual:0.00} атм, k = {bhp.Slope:0.0000} атм/сут.");
            }

            var coverage = 100.0 * measuredDays / periodDays;
            items.Add(
                coverage >= 80
                    ? $"Плотность замеров высокая ({coverage:0} % суток периода) — регрессия и аномалии статистически устойчивы."
                    : $"Плотность замеров {coverage:0} % суток периода — выводы осторожные: много дней без факта, расчёт заполняет пробелы линией тренда.");

            items.Add(
                anomalyShare >= 25
                    ? $"Доля аномалий по нефти {anomalyShare:0.0} % — режим работы нестабилен либо модель линейного тренда плохо описывает период."
                    : anomalyShare >= 10
                        ? $"Доля аномалий по нефти {anomalyShare:0.0} % — есть отдельные сбои режима, в целом скважина следует тренду."
                        : $"Доля аномалий по нефти {anomalyShare:0.0} % — фактический режим хорошо согласуется с расчётной линией.");

            if (liquid is { IsReady: true } && oil is { IsReady: true }
                && liquid.AverageActual is > 0 && oil.AverageActual is not null)
            {
                var oilShare = 100.0 * oil.AverageActual.Value / liquid.AverageActual.Value;
                if (oilShare is >= 0 and <= 100)
                    items.Add($"Доля нефти в жидкости (по средним): ~{oilShare:0.0} %.");
            }

            return items;
        }

        private static List<string> BuildFieldJudgments(
            IReadOnlyList<Well> network,
            string? fieldName,
            DateTime from,
            DateTime to,
            string wellTitle)
        {
            var items = new List<string>();
            var field = string.IsNullOrWhiteSpace(fieldName) ? "моделируемого объекта" : fieldName;
            items.Add($"Суждение по месторождению «{field}» сформировано по фонду скважин, загруженному в модель.");

            if (network.Count == 0)
            {
                items.Add("Данных по фонду недостаточно: сеть скважин пуста.");
                return items;
            }

            var producers = network.Where(IsProducer).ToList();
            var injectors = network.Where(well =>
                string.Equals(well.WellType, "Injection", StringComparison.OrdinalIgnoreCase)
                || string.Equals(well.WellType, "INJ", StringComparison.OrdinalIgnoreCase)).ToList();
            var active = network.Count(well =>
                string.Equals(well.Status, "Active", StringComparison.OrdinalIgnoreCase));

            items.Add(
                $"Фонд: {network.Count} скв. (добывающих {producers.Count}, нагнетательных {injectors.Count}), " +
                $"в работе — {active}.");

            var fieldRates = producers
                .Select(well => AverageOilInPeriod(well, from, to))
                .Where(value => value.HasValue)
                .Select(value => value!.Value)
                .ToList();

            if (fieldRates.Count > 0)
            {
                var avg = fieldRates.Average();
                var median = fieldRates.OrderBy(v => v).ElementAt(fieldRates.Count / 2);
                items.Add(
                    $"По добывающему фонду за тот же период средний дебит нефти ~{avg:0.00} т/сут " +
                    $"(медиана {median:0.00} т/сут, выборка {fieldRates.Count} скв.).");

                var wellAvg = producers
                    .Where(well => wellTitle.Contains(well.Id, StringComparison.OrdinalIgnoreCase)
                                   || (!string.IsNullOrWhiteSpace(well.Name)
                                       && wellTitle.Contains(well.Name, StringComparison.OrdinalIgnoreCase)))
                    .Select(well => AverageOilInPeriod(well, from, to))
                    .FirstOrDefault(value => value.HasValue);

                if (wellAvg.HasValue)
                {
                    var ratio = avg <= 0 ? 0 : 100.0 * wellAvg.Value / avg;
                    items.Add(
                        ratio >= 120
                            ? $"Анализируемая скважина работает выше среднего по фонду (~{ratio:0} % от среднего дебита)."
                            : ratio <= 80
                                ? $"Дебит нефти скважины ниже среднего по фонду (~{ratio:0} %). Для газоконденсатной скважины это не повод назначать ГТМ: смотреть Qг и тренд последних недель."
                                : $"Дебит анализируемой скважины близок к среднему по фонду (~{ratio:0} %).");
                }
            }
            else
            {
                items.Add("По фонду за выбранный период мало замеров нефти — сравнение скважины с месторождением ограничено.");
            }

            if (injectors.Count > 0 && producers.Count > 0)
            {
                var ratio = (double)injectors.Count / producers.Count;
                items.Add(
                    ratio >= 0.4
                        ? "Соотношение нагнетательных и добывающих указывает на развитую систему ППД."
                        : "Доля нагнетательных относительно добывающих невелика — влияние ППД на отдельные скважины может быть неравномерным.");
            }

            return items;
        }

        private static List<string> BuildForecastConclusions(ActualizationReportData report)
        {
            var items = new List<string>();
            if (report.Forecasts.Count == 0)
            {
                items.Add("Прогноз не построен: недостаточно фактических точек в периоде (нужно более одного замера) или параметры регрессии не готовы.");
                return items;
            }

            items.Add($"Горизонт прогноза: {report.Horizon} сут от {report.PeriodTo:dd.MM.yyyy}.");

            if (report.Forecasts.TryGetValue("OilRate", out var oilForecast) && oilForecast.Methods.Count > 0)
            {
                var best = oilForecast.Methods.FirstOrDefault(method => method.Key == oilForecast.BestKey)
                           ?? oilForecast.Methods.OrderBy(method => method.Mae).First();
                items.Add(
                    $"По дебиту нефти наилучшее приближение к истории: «{best.Title}» (MAE = {best.Mae:0.00} т/сут). {best.Formula}.");

                var lastForecast = oilForecast.Points.LastOrDefault(point => point.IsForecast);
                var firstForecast = oilForecast.Points.FirstOrDefault(point => point.IsForecast);
                if (lastForecast != null && firstForecast != null
                    && lastForecast.Values.TryGetValue(best.Key, out var end)
                    && firstForecast.Values.TryGetValue(best.Key, out var start))
                {
                    var delta = end - start;
                    items.Add(
                        delta < -0.5
                            ? $"Рекомендуемый метод ожидает снижение дебита нефти с {start:0.00} до {end:0.00} т/сут к концу горизонта."
                            : delta > 0.5
                                ? $"Рекомендуемый метод ожидает рост дебита нефти с {start:0.00} до {end:0.00} т/сут — проверить физическую правдоподобность."
                                : $"На горизонте дебит нефти по рекомендуемому методу остаётся около {end:0.00} т/сут.");
                }
            }

            foreach (var definition in MeasurementParameters.All.Where(item => item.Key is not ("OilRate" or "Temperature")))
            {
                if (!report.Forecasts.TryGetValue(definition.Key, out var bundle) || bundle.Methods.Count == 0)
                    continue;
                var best = bundle.Methods.FirstOrDefault(method => method.Key == bundle.BestKey)
                           ?? bundle.Methods.OrderBy(method => method.Mae).First();
                items.Add($"{definition.Title}: лучший метод «{best.Title}», MAE = {best.Mae:0.00} {definition.Unit}.");
            }

            return items;
        }

        private static List<string> BuildRecommendations(
            ParameterLine? oil,
            ParameterLine? water,
            ParameterLine? bhp,
            double anomalyShare,
            IReadOnlyList<AnomalyFinding> anomalies,
            bool hasForecast)
        {
            var items = new List<string>();
            if (oil is { Slope: < -0.05 })
                items.Add("Падающий тренд нефти: рассмотреть оптимизацию режима (штуцер, ЭЦН) или кандидатуру на ГТМ.");
            if (water is { Slope: > 0.05 })
                items.Add("Рост дебита воды: усилить мониторинг обводнения, проверить целостность изоляции и работу соседних нагнетательных.");
            if (bhp is { Slope: < -0.2 } && oil is { Slope: < 0 })
                items.Add("Одновременное падение дебита и забойного давления указывает на истощение притока — актуализировать ГДМ и пластовое давление.");
            if (anomalyShare >= 20)
                items.Add("Высокая доля аномалий: сверить качество замеров АСУ ТП / лабораторных определений и исключить выбросы перед калибровкой модели.");
            if (anomalies.Any(item => item.Severity == "high"))
                items.Add("Есть аномалии с |δ| ≥ 25 % — описать их в журнале скважины и при необходимости повторить замер.");
            if (!hasForecast)
                items.Add("Дополнить отчёт прогнозом несколькими методами (Арпс — базовый) для оценки добычи на горизонте планирования.");
            if (items.Count == 0)
                items.Add("Режим скважины в целом согласован с трендом; достаточно штатного мониторинга и периодической актуализации модели.");
            return items;
        }

        private static double? EstimateWaterCut(RetrospectiveAnalysisResult retro)
        {
            var pairs = retro.Days
                .Where(day => day.HasMeasurement)
                .Select(day =>
                {
                    day.Parameters.TryGetValue("WaterRate", out var w);
                    day.Parameters.TryGetValue("LiquidRate", out var l);
                    return (W: w, L: l);
                })
                .Where(pair => pair.W is { HasFact: true } && pair.L is { HasFact: true, Fact: > 0 })
                .Select(pair => 100.0 * pair.W!.Fact / pair.L!.Fact)
                .ToList();

            return pairs.Count == 0 ? null : pairs.Average();
        }

        private static string DescribeSlope(double slope, string unitPerDay) =>
            slope switch
            {
                > 0.05 => $"рост (~{slope:0.0000} {unitPerDay} за сутки)",
                < -0.05 => $"падение (~{slope:0.0000} {unitPerDay} за сутки)",
                _ => "близкий к горизонтальному"
            };

        private static bool IsProducer(Well well) =>
            string.Equals(well.WellType, "WELL", StringComparison.OrdinalIgnoreCase)
            || string.Equals(well.WellType, "Oil", StringComparison.OrdinalIgnoreCase)
            || string.Equals(well.WellType, "Gas", StringComparison.OrdinalIgnoreCase)
            || string.Equals(well.WellType, "Producer", StringComparison.OrdinalIgnoreCase);

        private static double? AverageOilInPeriod(Well well, DateTime from, DateTime to)
        {
            var values = well.Measurements
                .Where(item => item.Date.Date >= from.Date && item.Date.Date <= to.Date)
                .Select(item => (double?)item.OilRate)
                .Where(value => value.HasValue)
                .Select(value => value!.Value)
                .ToList();
            return values.Count == 0 ? null : values.Average();
        }
    }
}

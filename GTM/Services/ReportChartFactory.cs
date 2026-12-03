using GTM.ViewModels;
using ScottPlot;

namespace GTM.Services
{
    public static class ReportChartFactory
    {
        public static IReadOnlyList<ReportChartImage> Build(ActualizationReportData report)
        {
            var charts = new List<ReportChartImage>();
            var oilChart = OilRateChart(report);
            if (oilChart != null)
                charts.Add(oilChart);

            var multi = MultiParameterChart(report);
            if (multi != null)
                charts.Add(multi);

            var anomalies = AnomalyBarsChart(report);
            if (anomalies != null)
                charts.Add(anomalies);

            var forecast = ForecastChart(report);
            if (forecast != null)
                charts.Add(forecast);

            var plastPressure = PlastSeriesChart(report, "ReservoirPressure", "Пластовое давление", "атм", new Color(245, 158, 11));
            if (plastPressure != null)
                charts.Add(plastPressure);

            var plastOil = PlastSeriesChart(report, "RemainingOil", "Остаточные запасы нефти", "тыс. т", new Color(47, 128, 237));
            if (plastOil != null)
                charts.Add(plastOil);

            var plastForecast = PlastForecastChart(report);
            if (plastForecast != null)
                charts.Add(plastForecast);

            return charts;
        }

        private static ReportChartImage? PlastSeriesChart(
            ActualizationReportData report,
            string key,
            string title,
            string unit,
            Color color)
        {
            var days = report.PlastRetro.Days;
            if (days.Count == 0)
                return null;

            var xs = new List<double>();
            var ys = new List<double>();
            var calcXs = days.Select(day => day.Date.ToOADate()).ToArray();
            var calcYs = days.Select(day =>
                day.Parameters.TryGetValue(key, out var value) ? value.Calculated : double.NaN).ToArray();

            foreach (var day in days)
            {
                if (!day.Parameters.TryGetValue(key, out var value) || !value.HasFact)
                    continue;
                xs.Add(day.Date.ToOADate());
                ys.Add(value.Fact);
            }

            if (xs.Count == 0)
                return null;

            var plot = new Plot();
            plot.Title(title);
            plot.YLabel(unit);
            plot.XLabel("Дата");
            var fact = plot.Add.Scatter(xs.ToArray(), ys.ToArray());
            fact.LegendText = "Факт";
            fact.Color = color;
            fact.LineWidth = 2;
            fact.MarkerSize = 5;
            var calc = plot.Add.Scatter(calcXs, calcYs);
            calc.LegendText = "Расчёт";
            calc.Color = new Color(253, 126, 20);
            calc.LineWidth = 2;
            calc.MarkerSize = 0;
            calc.LinePattern = LinePattern.Dashed;
            plot.Axes.DateTimeTicksBottom();
            plot.ShowLegend();
            return new ReportChartImage { Title = title, Png = plot.GetImageBytes(960, 420) };
        }

        private static ReportChartImage? PlastForecastChart(ActualizationReportData report)
        {
            if (!report.PlastForecasts.TryGetValue("RemainingOil", out var bundle) || bundle.Points.Count == 0)
                return null;

            var plot = new Plot();
            plot.Title("Прогноз остаточных запасов нефти пласта");
            plot.YLabel("тыс. т");
            plot.XLabel("Дата");

            var factXs = new List<double>();
            var factYs = new List<double>();
            foreach (var point in bundle.Points.Where(item => !item.IsForecast && item.Fact.HasValue))
            {
                factXs.Add(point.Date.ToOADate());
                factYs.Add(point.Fact!.Value);
            }

            if (factXs.Count > 0)
            {
                var fact = plot.Add.Scatter(factXs.ToArray(), factYs.ToArray());
                fact.LegendText = "Факт";
                fact.Color = new Color(47, 128, 237);
                fact.LineWidth = 0;
                fact.MarkerSize = 6;
            }

            foreach (var method in bundle.Methods)
            {
                var xs = bundle.Points.Select(point => point.Date.ToOADate()).ToArray();
                var ys = bundle.Points.Select(point =>
                    point.Values.TryGetValue(method.Key, out var number) ? number : double.NaN).ToArray();
                var series = plot.Add.Scatter(xs, ys);
                series.LegendText = method.Title;
                series.LineWidth = 2;
                series.MarkerSize = 0;
                series.LinePattern = method.Key == bundle.BestKey ? LinePattern.Solid : LinePattern.Dashed;
            }

            plot.Axes.DateTimeTicksBottom();
            plot.ShowLegend();
            return new ReportChartImage
            {
                Title = "Прогноз остаточных запасов нефти пласта",
                Png = plot.GetImageBytes(960, 420)
            };
        }

        private static ReportChartImage? OilRateChart(ActualizationReportData report)
        {
            var days = report.Retro.Days;
            if (days.Count == 0)
                return null;

            var plot = new Plot();
            plot.Title("Дебит нефти: факт и расчёт");
            plot.YLabel("т/сут");
            plot.XLabel("Дата");

            var xs = days.Select(day => day.Date.ToOADate()).ToArray();
            var calculated = days.Select(day =>
                day.Parameters.TryGetValue("OilRate", out var value) ? value.Calculated : double.NaN).ToArray();
            var factXs = new List<double>();
            var factYs = new List<double>();
            var anomalyXs = new List<double>();
            var anomalyYs = new List<double>();

            foreach (var day in days)
            {
                if (!day.Parameters.TryGetValue("OilRate", out var value) || !value.HasFact)
                    continue;
                var x = day.Date.ToOADate();
                if (value.IsAnomaly)
                {
                    anomalyXs.Add(x);
                    anomalyYs.Add(value.Fact);
                }
                else
                {
                    factXs.Add(x);
                    factYs.Add(value.Fact);
                }
            }

            var calc = plot.Add.Scatter(xs, calculated);
            calc.LegendText = "Расчёт";
            calc.Color = new Color(253, 126, 20);
            calc.LineWidth = 2;
            calc.MarkerSize = 0;

            if (factXs.Count > 0)
            {
                var fact = plot.Add.Scatter(factXs.ToArray(), factYs.ToArray());
                fact.LegendText = "Факт";
                fact.Color = new Color(47, 128, 237);
                fact.LineWidth = 0;
                fact.MarkerSize = 7;
            }

            if (anomalyXs.Count > 0)
            {
                var anomaly = plot.Add.Scatter(anomalyXs.ToArray(), anomalyYs.ToArray());
                anomaly.LegendText = "Аномалия";
                anomaly.Color = new Color(220, 53, 69);
                anomaly.LineWidth = 0;
                anomaly.MarkerSize = 10;
            }

            plot.Axes.DateTimeTicksBottom();
            plot.ShowLegend();
            return new ReportChartImage
            {
                Title = "Дебит нефти: факт и расчёт",
                Png = plot.GetImageBytes(960, 420)
            };
        }

        private static ReportChartImage? MultiParameterChart(ActualizationReportData report)
        {
            var days = report.Retro.Days;
            if (days.Count == 0)
                return null;

            var keys = new[] { "OilRate", "LiquidRate", "WaterRate" };
            var colors = new[]
            {
                new Color(47, 128, 237),
                new Color(34, 160, 107),
                new Color(14, 165, 233)
            };

            var plot = new Plot();
            plot.Title("Динамика дебитов (факт)");
            plot.YLabel("Значение");
            plot.XLabel("Дата");

            var any = false;
            for (var i = 0; i < keys.Length; i++)
            {
                var key = keys[i];
                var definition = MeasurementParameters.Resolve(key);
                var xs = new List<double>();
                var ys = new List<double>();
                foreach (var day in days)
                {
                    if (!day.Parameters.TryGetValue(key, out var value) || !value.HasFact)
                        continue;
                    xs.Add(day.Date.ToOADate());
                    ys.Add(value.Fact);
                }

                if (xs.Count == 0)
                    continue;

                any = true;
                var series = plot.Add.Scatter(xs.ToArray(), ys.ToArray());
                series.LegendText = $"{definition.Title}, {definition.Unit}";
                series.Color = colors[i];
                series.LineWidth = 2;
                series.MarkerSize = 4;
            }

            if (!any)
                return null;

            plot.Axes.DateTimeTicksBottom();
            plot.ShowLegend();
            return new ReportChartImage
            {
                Title = "Динамика дебитов (факт)",
                Png = plot.GetImageBytes(960, 420)
            };
        }

        private static ReportChartImage? AnomalyBarsChart(ActualizationReportData report)
        {
            var lines = report.Retro.Lines.Where(line => line.IsReady).ToList();
            if (lines.Count == 0)
                return null;

            var plot = new Plot();
            plot.Title("Число аномалий по параметрам");
            plot.YLabel("Суток");

            var positions = Enumerable.Range(0, lines.Count).Select(i => (double)i).ToArray();
            var values = lines.Select(line => (double)line.AnomalyDayCount).ToArray();
            var bars = plot.Add.Bars(positions, values);
            bars.Color = new Color(220, 53, 69);

            plot.Axes.Bottom.SetTicks(positions, lines.Select(line => line.Title).ToArray());
            plot.Axes.Bottom.TickLabelStyle.Rotation = 45;
            plot.Axes.Bottom.MinimumSize = 80;
            return new ReportChartImage
            {
                Title = "Число аномалий по параметрам",
                Png = plot.GetImageBytes(960, 420)
            };
        }

        private static ReportChartImage? ForecastChart(ActualizationReportData report)
        {
            if (!report.Forecasts.TryGetValue("OilRate", out var bundle) || bundle.Points.Count == 0)
                return null;

            var plot = new Plot();
            plot.Title("Прогноз дебита нефти");
            plot.YLabel("т/сут");
            plot.XLabel("Дата");

            var factXs = new List<double>();
            var factYs = new List<double>();
            foreach (var point in bundle.Points.Where(item => !item.IsForecast && item.Fact.HasValue))
            {
                factXs.Add(point.Date.ToOADate());
                factYs.Add(point.Fact!.Value);
            }

            if (factXs.Count > 0)
            {
                var fact = plot.Add.Scatter(factXs.ToArray(), factYs.ToArray());
                fact.LegendText = "Факт";
                fact.Color = new Color(47, 128, 237);
                fact.LineWidth = 0;
                fact.MarkerSize = 6;
            }

            var palette = new Dictionary<string, Color>
            {
                [ForecastMethods.Arps] = new Color(220, 53, 69),
                [ForecastMethods.Base] = new Color(253, 126, 20),
                [ForecastMethods.MovingAverage] = new Color(34, 160, 107),
                [ForecastMethods.Trend] = new Color(124, 58, 237)
            };

            foreach (var method in bundle.Methods)
            {
                var xs = bundle.Points.Select(point => point.Date.ToOADate()).ToArray();
                var ys = bundle.Points.Select(point =>
                    point.Values.TryGetValue(method.Key, out var number) ? number : double.NaN).ToArray();
                var series = plot.Add.Scatter(xs, ys);
                series.LegendText = method.Title;
                series.Color = palette.GetValueOrDefault(method.Key, new Color(17, 24, 39));
                series.LineWidth = 2;
                series.MarkerSize = 0;
                series.LinePattern = method.Key == bundle.BestKey ? LinePattern.Solid : LinePattern.Dashed;
            }

            plot.Axes.DateTimeTicksBottom();
            plot.ShowLegend();
            return new ReportChartImage
            {
                Title = "Прогноз дебита нефти",
                Png = plot.GetImageBytes(960, 420)
            };
        }
    }
}

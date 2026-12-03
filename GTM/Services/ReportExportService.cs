using ClosedXML.Excel;
using GTM.Models;
using GTM.ViewModels;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GTM.Services
{
    public sealed class ActualizationReportData
    {
        public string JobName { get; init; } = string.Empty;
        public string ModelName { get; init; } = string.Empty;
        public string FieldName { get; init; } = string.Empty;
        public string WellTitle { get; init; } = string.Empty;
        public DateTime PeriodFrom { get; init; }
        public DateTime PeriodTo { get; init; }
        public int Horizon { get; init; }
        public RetrospectiveAnalysisResult Retro { get; init; } = new();
        public IReadOnlyDictionary<string, ForecastBundle> Forecasts { get; init; } =
            new Dictionary<string, ForecastBundle>();
        public Plast? Plast { get; init; }
        public RetrospectiveAnalysisResult PlastRetro { get; init; } = new();
        public IReadOnlyDictionary<string, ForecastBundle> PlastForecasts { get; init; } =
            new Dictionary<string, ForecastBundle>();
        public PlastLifeEstimate? PlastLife { get; init; }
        public ReportInsightDocument Insights { get; set; } = new();
    }

    public class ReportExportService
    {
        static ReportExportService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
            var font = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
            if (File.Exists(font))
                QuestPDF.Drawing.FontManager.RegisterFont(File.OpenRead(font));
        }

        public byte[] BuildExcel(ActualizationReportData report)
        {
            using var workbook = new XLWorkbook();
            WriteSummary(workbook.AddWorksheet("Сводка"), report);
            WriteInsights(workbook.AddWorksheet("Выводы"), report);
            WriteAnomalies(workbook.AddWorksheet("Аномалии"), report);
            WriteRetro(workbook.AddWorksheet("Ретроспектива"), report);
            if (report.Forecasts.Count > 0)
                WriteForecast(workbook.AddWorksheet("Прогноз"), report);
            WritePlastSheet(workbook.AddWorksheet("Пласт"), report);
            WriteChartsSheet(workbook.AddWorksheet("Графики"), report);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        public byte[] BuildPdf(ActualizationReportData report)
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(24);
                    page.DefaultTextStyle(style => style.FontFamily("Arial").FontSize(9));
                    page.Header().Text($"Отчёт по актуализации · {report.JobName}").FontSize(14).Bold();
                    page.Footer().AlignRight().Text(text =>
                    {
                        text.Span("Стр. ");
                        text.CurrentPageNumber();
                        text.Span(" / ");
                        text.TotalPages();
                    });
                    page.Content().Column(column =>
                    {
                        column.Spacing(8);
                        column.Item().Text($"Модель: {report.ModelName}. Месторождение: {(string.IsNullOrWhiteSpace(report.FieldName) ? "—" : report.FieldName)}. Скважина: {report.WellTitle}.");
                        column.Item().Text($"Период: {report.PeriodFrom:dd.MM.yyyy} — {report.PeriodTo:dd.MM.yyyy}. Горизонт прогноза: {report.Horizon} сут.");

                        column.Item().PaddingTop(4).Text("Резюме").Bold().FontSize(12);
                        column.Item().Text(report.Insights.ExecutiveSummary);

                        WriteBulletBlock(column, "Суждения о работе скважины", report.Insights.WellJudgments);
                        WriteBulletBlock(column, "Суждения о месторождении", report.Insights.FieldJudgments);
                        WriteBulletBlock(column, "Состояние пласта", report.Insights.PlastJudgments);
                        WriteBulletBlock(column, "Выводы по прогнозу", report.Insights.ForecastConclusions);
                        WriteBulletBlock(column, "Рекомендации", report.Insights.Recommendations);

                        if (report.Insights.Anomalies.Count > 0)
                        {
                            column.Item().PaddingTop(6).Text("Описание аномалий").Bold().FontSize(12);
                            foreach (var anomaly in report.Insights.Anomalies.Take(40))
                                column.Item().Text($"• {anomaly.Description}");
                            if (report.Insights.Anomalies.Count > 40)
                                column.Item().Text($"… и ещё {report.Insights.Anomalies.Count - 40} записей (см. Excel).");
                        }

                        foreach (var chart in report.Insights.Charts)
                        {
                            column.Item().PaddingTop(8).Text(chart.Title).Bold().FontSize(11);
                            column.Item().MaxHeight(280).Image(chart.Png).FitArea();
                        }

                        column.Item().PaddingTop(8).Text("Коэффициенты линейной регрессии").Bold().FontSize(12);
                        column.Item().Element(child => LinesTable(child, report));
                        foreach (var line in report.Retro.Lines.Where(item => item.IsReady))
                        {
                            column.Item().PaddingTop(8).Text($"{line.Title}, {line.Unit}").Bold().FontSize(12);
                            column.Item().Element(child => ParameterTable(child, report, line.Key));
                        }
                    });
                });
            }).GeneratePdf();
        }

        private static void WriteBulletBlock(ColumnDescriptor column, string title, IReadOnlyList<string> items)
        {
            if (items.Count == 0)
                return;
            column.Item().PaddingTop(6).Text(title).Bold().FontSize(12);
            foreach (var item in items)
                column.Item().Text($"• {item}");
        }

        private static void LinesTable(IContainer container, ActualizationReportData report)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                });
                table.Header(header =>
                {
                    foreach (var title in new[] { "Параметр", "k", "b", "Средний факт", "Аномалий" })
                        header.Cell().Element(HeaderCell).Text(title);
                });
                foreach (var line in report.Retro.Lines)
                {
                    table.Cell().Element(BodyCell).Text($"{line.Title}, {line.Unit}");
                    table.Cell().Element(BodyCell).Text(line.Slope.ToString("0.0000"));
                    table.Cell().Element(BodyCell).Text(line.Intercept.ToString("0.00"));
                    table.Cell().Element(BodyCell).Text(line.AverageActual?.ToString("0.00") ?? "—");
                    table.Cell().Element(BodyCell).Text(line.AnomalyDayCount.ToString());
                }
            });
        }

        private static void ParameterTable(IContainer container, ActualizationReportData report, string key)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(70);
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.ConstantColumn(80);
                });
                table.Header(header =>
                {
                    foreach (var title in new[] { "Дата", "Факт", "Расчёт", "Отклонение, %", "Оценка" })
                        header.Cell().Element(HeaderCell).Text(title);
                });
                foreach (var row in report.Retro.Days)
                {
                    row.Parameters.TryGetValue(key, out var value);
                    table.Cell().Element(BodyCell).Text(row.Date.ToString("dd.MM.yyyy"));
                    table.Cell().Element(BodyCell).Text(value is { HasFact: true } ? value.Fact.ToString("0.00") : "—");
                    table.Cell().Element(BodyCell).Text(value?.Calculated.ToString("0.00") ?? "—");
                    table.Cell().Element(BodyCell).Text(value is { HasFact: true } ? value.RelativeDeviationPercent.ToString("+0.00;-0.00;0") : "—");
                    table.Cell().Element(BodyCell).Text(value is { HasFact: true } ? (value.IsAnomaly ? "Аномалия" : "Норма") : "Нет замера");
                }
            });
        }

        private static IContainer HeaderCell(IContainer container) =>
            container.Background(Colors.Blue.Lighten4).Border(0.4f).BorderColor(Colors.Grey.Lighten1).Padding(3);

        private static IContainer BodyCell(IContainer container) =>
            container.Border(0.4f).BorderColor(Colors.Grey.Lighten2).Padding(2);

        private static void WriteSummary(IXLWorksheet sheet, ActualizationReportData report)
        {
            sheet.Cell(1, 1).Value = "Отчёт по актуализации";
            sheet.Cell(2, 1).Value = "Процесс";
            sheet.Cell(2, 2).Value = report.JobName;
            sheet.Cell(3, 1).Value = "Модель";
            sheet.Cell(3, 2).Value = report.ModelName;
            sheet.Cell(4, 1).Value = "Месторождение";
            sheet.Cell(4, 2).Value = string.IsNullOrWhiteSpace(report.FieldName) ? "—" : report.FieldName;
            sheet.Cell(5, 1).Value = "Скважина";
            sheet.Cell(5, 2).Value = report.WellTitle;
            sheet.Cell(6, 1).Value = "Период";
            sheet.Cell(6, 2).Value = $"{report.PeriodFrom:dd.MM.yyyy} — {report.PeriodTo:dd.MM.yyyy}";
            sheet.Cell(7, 1).Value = "Резюме";
            sheet.Cell(7, 2).Value = report.Insights.ExecutiveSummary;
            sheet.Range(7, 2, 7, 6).Merge();
            sheet.Cell(7, 2).Style.Alignment.WrapText = true;
            sheet.Row(7).Height = 60;

            sheet.Cell(9, 1).Value = "Параметр";
            sheet.Cell(9, 2).Value = "k";
            sheet.Cell(9, 3).Value = "b";
            sheet.Cell(9, 4).Value = "Средний факт";
            sheet.Cell(9, 5).Value = "Аномалий";
            var row = 10;
            foreach (var line in report.Retro.Lines)
            {
                sheet.Cell(row, 1).Value = $"{line.Title}, {line.Unit}";
                sheet.Cell(row, 2).Value = line.Slope;
                sheet.Cell(row, 3).Value = line.Intercept;
                if (line.AverageActual.HasValue)
                    sheet.Cell(row, 4).Value = line.AverageActual.Value;
                sheet.Cell(row, 5).Value = line.AnomalyDayCount;
                row++;
            }
            sheet.Columns().AdjustToContents();
        }

        private static void WriteInsights(IXLWorksheet sheet, ActualizationReportData report)
        {
            var row = 1;
            void Section(string title, IReadOnlyList<string> items)
            {
                sheet.Cell(row, 1).Value = title;
                sheet.Cell(row, 1).Style.Font.Bold = true;
                row++;
                foreach (var item in items)
                {
                    sheet.Cell(row, 1).Value = item;
                    sheet.Cell(row, 1).Style.Alignment.WrapText = true;
                    row++;
                }
                row++;
            }

            Section("Суждения о работе скважины", report.Insights.WellJudgments);
            Section("Суждения о месторождении", report.Insights.FieldJudgments);
            Section("Состояние пласта", report.Insights.PlastJudgments);
            Section("Выводы по прогнозу", report.Insights.ForecastConclusions);
            Section("Рекомендации", report.Insights.Recommendations);
            sheet.Column(1).Width = 120;
        }

        private static void WritePlastSheet(IXLWorksheet sheet, ActualizationReportData report)
        {
            var row = 1;
            if (report.Plast != null)
            {
                sheet.Cell(row, 1).Value = "Пласт";
                sheet.Cell(row++, 2).Value = $"{report.Plast.Name} ({report.Plast.Id})";
                sheet.Cell(row, 1).Value = "Флюид";
                sheet.Cell(row++, 2).Value = report.Plast.FluidType;
                sheet.Cell(row, 1).Value = "Pпл нач./тек.";
                sheet.Cell(row++, 2).Value = $"{report.Plast.InitialPressure:0.00} / {report.Plast.CurrentPressure:0.00}";
                sheet.Cell(row, 1).Value = "Запасы нефти нач./ост., тыс. т";
                sheet.Cell(row++, 2).Value = $"{report.Plast.InitialOilReserves:0.00} / {report.Plast.RemainingOilReserves:0.00}";
                sheet.Cell(row, 1).Value = "Запасы газа нач./ост., млн м³";
                sheet.Cell(row++, 2).Value = $"{report.Plast.InitialGasReserves:0.00} / {report.Plast.RemainingGasReserves:0.00}";
                sheet.Cell(row, 1).Value = "Источники данных";
                sheet.Cell(row++, 2).Value =
                    $"площадь={DataProvenance.Title(report.Plast.AreaSource)}; запасы={DataProvenance.Title(report.Plast.ReservesSource)}; P={DataProvenance.Title(report.Plast.PressureSource)}; m={DataProvenance.Title(report.Plast.PorositySource)}; k={DataProvenance.Title(report.Plast.PermeabilitySource)}";
                row++;
            }

            if (report.PlastLife != null)
            {
                sheet.Cell(row, 1).Value = "Оценка обеспеченности";
                sheet.Cell(row, 1).Style.Font.Bold = true;
                row++;
                sheet.Cell(row, 1).Value = report.PlastLife.Summary;
                sheet.Cell(row, 1).Style.Alignment.WrapText = true;
                row += 2;
            }

            if (report.PlastRetro.Days.Count == 0)
            {
                sheet.Columns().AdjustToContents();
                return;
            }

            sheet.Cell(row, 1).Value = "Дата";
            var column = 2;
            foreach (var line in report.PlastRetro.Lines)
            {
                sheet.Cell(row, column++).Value = $"{line.Title} факт";
                sheet.Cell(row, column++).Value = $"{line.Title} расчёт";
            }
            row++;
            foreach (var day in report.PlastRetro.Days)
            {
                sheet.Cell(row, 1).Value = day.Date.ToString("dd.MM.yyyy");
                column = 2;
                foreach (var line in report.PlastRetro.Lines)
                {
                    day.Parameters.TryGetValue(line.Key, out var value);
                    if (value is { HasFact: true })
                        sheet.Cell(row, column).Value = value.Fact;
                    column++;
                    if (value != null)
                        sheet.Cell(row, column).Value = value.Calculated;
                    column++;
                }
                row++;
            }
            sheet.Columns().AdjustToContents();
        }

        private static void WriteAnomalies(IXLWorksheet sheet, ActualizationReportData report)
        {
            sheet.Cell(1, 1).Value = "Дата";
            sheet.Cell(1, 2).Value = "Параметр";
            sheet.Cell(1, 3).Value = "Факт";
            sheet.Cell(1, 4).Value = "Расчёт";
            sheet.Cell(1, 5).Value = "δ, %";
            sheet.Cell(1, 6).Value = "Тяжесть";
            sheet.Cell(1, 7).Value = "Описание";
            var row = 2;
            foreach (var anomaly in report.Insights.Anomalies)
            {
                sheet.Cell(row, 1).Value = anomaly.Date.ToString("dd.MM.yyyy");
                sheet.Cell(row, 2).Value = $"{anomaly.ParameterTitle}, {anomaly.Unit}";
                sheet.Cell(row, 3).Value = anomaly.Fact;
                sheet.Cell(row, 4).Value = anomaly.Calculated;
                sheet.Cell(row, 5).Value = anomaly.DeviationPercent;
                sheet.Cell(row, 6).Value = anomaly.Severity == "high" ? "высокая" : "умеренная";
                sheet.Cell(row, 7).Value = anomaly.Description;
                sheet.Cell(row, 7).Style.Alignment.WrapText = true;
                row++;
            }
            sheet.SheetView.FreezeRows(1);
            sheet.Columns().AdjustToContents();
            sheet.Column(7).Width = 80;
        }

        private static void WriteChartsSheet(IXLWorksheet sheet, ActualizationReportData report)
        {
            sheet.Cell(1, 1).Value = "Графики отчёта";
            var row = 3;
            foreach (var chart in report.Insights.Charts)
            {
                sheet.Cell(row, 1).Value = chart.Title;
                sheet.Cell(row, 1).Style.Font.Bold = true;
                row++;
                using var stream = new MemoryStream(chart.Png);
                sheet.AddPicture(stream).MoveTo(sheet.Cell(row, 1)).Scale(0.75);
                row += 22;
            }
        }

        private static void WriteRetro(IXLWorksheet sheet, ActualizationReportData report)
        {
            sheet.Cell(1, 1).Value = "Дата";
            var column = 2;
            foreach (var line in report.Retro.Lines)
            {
                sheet.Cell(1, column++).Value = $"{line.Title} факт";
                sheet.Cell(1, column++).Value = $"{line.Title} расчёт";
                sheet.Cell(1, column++).Value = $"{line.Title} отклонение, %";
            }

            var rowIndex = 2;
            foreach (var day in report.Retro.Days)
            {
                sheet.Cell(rowIndex, 1).Value = day.Date.ToString("dd.MM.yyyy");
                column = 2;
                foreach (var line in report.Retro.Lines)
                {
                    day.Parameters.TryGetValue(line.Key, out var value);
                    if (value is { HasFact: true })
                        sheet.Cell(rowIndex, column).Value = value.Fact;
                    column++;
                    if (value != null)
                        sheet.Cell(rowIndex, column).Value = value.Calculated;
                    column++;
                    if (value is { HasFact: true })
                        sheet.Cell(rowIndex, column).Value = value.RelativeDeviationPercent;
                    column++;
                }
                rowIndex++;
            }
            sheet.SheetView.FreezeRows(1);
            sheet.Columns().AdjustToContents();
        }

        private static void WriteForecast(IXLWorksheet sheet, ActualizationReportData report)
        {
            var row = 1;
            foreach (var definition in MeasurementParameters.All)
            {
                if (!report.Forecasts.TryGetValue(definition.Key, out var bundle) || bundle.Points.Count == 0)
                    continue;

                sheet.Cell(row, 1).Value = $"{definition.Title}, {definition.Unit}";
                row++;
                foreach (var method in bundle.Methods)
                {
                    sheet.Cell(row, 1).Value = method.Title;
                    sheet.Cell(row, 2).Value = $"EUR={method.Eur:0.##}; P10/P50/P90={method.EurP10:0.##}/{method.EurP50:0.##}/{method.EurP90:0.##}; {method.Formula}";
                    row++;
                }
                sheet.Cell(row, 1).Value = "Дата";
                sheet.Cell(row, 2).Value = "Факт";
                var column = 3;
                foreach (var method in bundle.Methods)
                    sheet.Cell(row, column++).Value = method.Title;
                row++;
                foreach (var point in bundle.Points.Where(item => item.IsForecast))
                {
                    sheet.Cell(row, 1).Value = point.Date.ToString("dd.MM.yyyy");
                    column = 3;
                    foreach (var method in bundle.Methods)
                    {
                        if (point.Values.TryGetValue(method.Key, out var number))
                            sheet.Cell(row, column).Value = number;
                        column++;
                    }
                    row++;
                }
                row++;
            }
            sheet.Columns().AdjustToContents();
        }
    }
}

using GTM.Data;
using GTM.Models;
using GTM.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace GTM.Services
{
    public sealed class FieldReportBuilder
    {
        private readonly AppDbContext _db;
        private readonly IDataQualityService _quality;

        public FieldReportBuilder(AppDbContext db, IDataQualityService quality)
        {
            _db = db;
            _quality = quality;
        }

        public async Task<ReportBulletin> BuildAsync(FieldReport report, int modelId, CancellationToken cancellationToken)
        {
            var wells = await _db.Wells.AsNoTracking().Where(well => well.ModelId == modelId).ToListAsync(cancellationToken);
            var plasts = await _db.Plasts.AsNoTracking().Where(plast => plast.ModelId == modelId).ToListAsync(cancellationToken);
            var plastName = plasts.ToDictionary(plast => plast.Id, plast => string.IsNullOrWhiteSpace(plast.Name) ? plast.Id : plast.Name);

            var scopeWells = wells.Where(well => InScope(well, report)).Where(IsProducer).ToList();
            var from = report.PeriodFrom.Date;
            var to = report.PeriodTo.Date;
            var ids = scopeWells.Select(well => well.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var measurements = await _db.Measurements.AsNoTracking()
                .Where(item => item.ModelId == modelId && item.Date >= from && item.Date < to.AddDays(1))
                .ToListAsync(cancellationToken);
            measurements = measurements.Where(item => ids.Contains(item.WellId)).ToList();

            var lines = new List<ReportWellLine>();
            foreach (var well in scopeWells)
            {
                var series = measurements.Where(item => item.WellId == well.Id).OrderBy(item => item.Date).ToList();
                if (series.Count < 4)
                    continue;
                var last = series.TakeLast(Math.Min(21, Math.Max(2, series.Count / 2))).ToList();
                var prevCount = Math.Min(21, series.Count - last.Count);
                var prev = prevCount >= 3
                    ? series.Skip(series.Count - last.Count - prevCount).Take(prevCount).ToList()
                    : series.Take(Math.Max(2, series.Count / 3)).ToList();
                var oil1 = last.Average(item => item.OilRate);
                var oil0 = prev.Average(item => item.OilRate);
                var gas1 = last.Average(item => item.GasRate);
                var isGas = gas1 >= 20 && oil1 < 12;
                var baseRate = isGas ? prev.Average(item => item.GasRate) : oil0;
                var endRate = isGas ? gas1 : oil1;
                var decline = baseRate <= 1e-6 ? 0 : 100d * (baseRate - endRate) / baseRate;
                var liquid = last.Sum(item => item.LiquidRate);
                var water = last.Sum(item => item.WaterRate);
                lines.Add(new ReportWellLine
                {
                    WellId = well.Id,
                    Name = string.IsNullOrWhiteSpace(well.Name) ? well.Id : well.Name,
                    Plast = well.PlastId != null && plastName.TryGetValue(well.PlastId, out var title) ? title : well.PlastId ?? "—",
                    Oil = Math.Round(oil1, 2),
                    Gas = Math.Round(gas1, 2),
                    WaterCut = liquid <= 0 ? 0 : Math.Round(100d * water / liquid, 1),
                    DeclinePercent = Math.Round(decline, 1),
                    ForecastEur = report.IncludeForecast ? Math.Round(EstimateEur(series, report.HorizonDays), 1) : 0
                });
            }

            var top = lines.OrderByDescending(item => item.DeclinePercent).Take(Math.Clamp(report.TopCount, 3, 30)).ToList();
            var lastDay = measurements.Count == 0 ? (DateTime?)null : measurements.Max(item => item.Date).Date;
            var dayRows = lastDay == null ? new List<Measurement>() : measurements.Where(item => item.Date.Date == lastDay).ToList();
            var scopeLabel = report.Scope switch
            {
                ReportScopes.Well => scopeWells.FirstOrDefault()?.Name ?? report.WellId ?? "скважина",
                ReportScopes.Plast => report.PlastId != null && plastName.TryGetValue(report.PlastId, out var name) ? name : report.PlastId ?? "пласт",
                _ => "все добывающие скважины"
            };

            var bulletin = new ReportBulletin
            {
                Headline = $"{report.Name}: {scopeLabel}, {from:dd.MM.yyyy}—{to:dd.MM.yyyy}.",
                Wells = top
            };
            bulletin.Summary.Add($"В выборке {scopeWells.Count} добывающих скважин, с историей в периоде — {lines.Count}.");
            if (dayRows.Count > 0)
            {
                bulletin.Summary.Add(
                    $"На {lastDay:dd.MM.yyyy}: нефть {dayRows.Sum(item => item.OilRate):0.0} т/сут, " +
                    $"газ {dayRows.Sum(item => item.GasRate):0.0} тыс. м³/сут, " +
                    $"жидкость {dayRows.Sum(item => item.LiquidRate):0.0} м³/сут.");
            }
            else
                bulletin.Summary.Add("В выбранном периоде нет замеров по этой выборке.");

            var producers = wells.Where(IsProducer).ToList();
            var injectors = wells.Where(IsInjector).ToList();
            bulletin.Fund.Add($"Фонд модели: добывающих {producers.Count}, нагнетательных {injectors.Count}, площадок {wells.Count(IsHub)}.");
            bulletin.Fund.Add(
                $"В работе {producers.Count(IsWorking)}, простой и ремонт {producers.Count(well => !IsWorking(well))}.");

            if (report.IncludeForecast)
            {
                var eur = lines.Sum(item => item.ForecastEur);
                bulletin.Forecast.Add(
                    $"Грубый прогноз по экспоненте последних недель, горизонт {report.HorizonDays} сут: " +
                    $"суммарно около {eur:0.0} т нефти по скважинам выборки. Это не замена кривым Арпса по одной скважине.");
                if (top.Count > 0)
                    bulletin.Forecast.Add("Сильнее прочих за последние недели падают: " + string.Join(", ", top.Take(5).Select(item => $"{item.Name} ({item.DeclinePercent:0.0} %)")) + ".");
            }

            if (report.IncludeQuality)
            {
                var quality = await _quality.AnalyzeModelAsync(modelId, cancellationToken);
                var scoped = quality.Issues.Where(item => ids.Contains(item.WellId)).ToList();
                bulletin.Quality.Add(
                    scoped.Count == 0
                        ? "По скважинам отчёта пропусков, дублей и выбросов не отмечено."
                        : $"Замечаний по качеству в выборке: {scoped.Count} (всего по модели пропусков {quality.GapCount}, дублей {quality.DuplicateCount}, выбросов {quality.OutlierCount}).");
            }

            if (report.IncludePlans || report.IncludeEconomics)
            {
                var plans = await _db.GtmInterventions.AsNoTracking()
                    .Where(item => item.ModelId == modelId && item.Status != GtmInterventionStatuses.Cancelled)
                    .ToListAsync(cancellationToken);
                plans = plans.Where(item =>
                    report.Scope == ReportScopes.All
                    || (report.Scope == ReportScopes.Well && string.Equals(item.WellId, report.WellId, StringComparison.OrdinalIgnoreCase))
                    || (report.Scope == ReportScopes.Plast && (string.Equals(item.PlastId, report.PlastId, StringComparison.OrdinalIgnoreCase) || (item.WellId != null && ids.Contains(item.WellId)))))
                    .ToList();
                if (plans.Count == 0)
                    bulletin.Plans.Add("Запланированных работ по этой выборке нет.");
                else if (report.IncludePlans)
                {
                    bulletin.Plans.Add($"Работ в программе: {plans.Count}, ожидаемый прирост {plans.Sum(item => item.ExpectedOilGain):0.0} т/сут.");
                    foreach (var item in plans.OrderBy(row => row.PlannedDate).Take(8))
                        bulletin.Plans.Add($"{item.PlannedDate:dd.MM.yyyy} · {GtmInterventionTypes.TitleWithExpand(item.Type)} · {item.WellId ?? "—"} · +{item.ExpectedOilGain:0.0} т/сут на {item.EffectDecayDays} сут.");
                }

                if (report.IncludeEconomics && plans.Count > 0)
                {
                    var cost = plans.Sum(item => GtmEconomics.CostRub(item.Type));
                    var daily = plans.Sum(item => Math.Max(0, item.ExpectedOilGain) * GtmEconomics.OilPriceRubPerTon);
                    bulletin.Plans.Add($"Оценка затрат {cost:0} руб при цене нефти {GtmEconomics.OilPriceRubPerTon:0} руб/т. Суточная выручка прироста около {daily:0} руб.");
                }
            }

            return bulletin;
        }

        private static bool InScope(Well well, FieldReport report) => report.Scope switch
        {
            ReportScopes.Well => string.Equals(well.Id, report.WellId, StringComparison.OrdinalIgnoreCase),
            ReportScopes.Plast => string.Equals(well.PlastId, report.PlastId, StringComparison.OrdinalIgnoreCase),
            _ => true
        };

        private static bool IsProducer(Well well) => !IsInjector(well) && !IsHub(well);

        private static bool IsHub(Well well)
        {
            var type = (well.WellType ?? string.Empty).ToUpperInvariant();
            return type is "UKPG" or "GTM" or "GCP" or "DKS" or "GPZ" or "SRG";
        }

        private static bool IsInjector(Well well)
        {
            var type = well.WellType ?? string.Empty;
            return type.Contains("INJ", StringComparison.OrdinalIgnoreCase)
                   || type.Contains("Injection", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsWorking(Well well)
        {
            if (well.FundStatus is WellFundStatuses.Stopped or WellFundStatuses.Repair)
                return false;
            var status = well.Status ?? string.Empty;
            return !status.Equals("Stopped", StringComparison.OrdinalIgnoreCase)
                   && !status.Equals("Inactive", StringComparison.OrdinalIgnoreCase);
        }

        private static double EstimateEur(IReadOnlyList<Measurement> series, int horizon)
        {
            horizon = Math.Clamp(horizon, 1, 365);
            var tail = series.TakeLast(Math.Min(30, series.Count)).ToList();
            var qEnd = tail.TakeLast(Math.Min(5, tail.Count)).Average(item => item.OilRate);
            if (qEnd <= 0)
                return 0;
            var early = tail.Take(Math.Min(5, tail.Count)).Average(item => item.OilRate);
            var dt = Math.Max(1, (tail[^1].Date.Date - tail[0].Date.Date).TotalDays);
            var di = early > qEnd && qEnd > 0 ? Math.Clamp(Math.Log(early / qEnd) / dt, 0.001, 0.05) : 0.005;
            return qEnd * (1 - Math.Exp(-di * horizon)) / di;
        }
    }
}

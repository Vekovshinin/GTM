using GTM.Data;
using GTM.Models;
using Microsoft.EntityFrameworkCore;

namespace GTM.Services
{
    public sealed class DataQualityIssue
    {
        public string WellId { get; init; } = string.Empty;
        public DateTime? Date { get; init; }
        public string Kind { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;
        public int? MeasurementId { get; init; }
    }

    public sealed class DataQualityReport
    {
        public IReadOnlyList<DataQualityIssue> Issues { get; init; } = Array.Empty<DataQualityIssue>();
        public int GapCount { get; init; }
        public int DuplicateCount { get; init; }
        public int OutlierCount { get; init; }
    }

    public interface IDataQualityService
    {
        Task<DataQualityReport> AnalyzeModelAsync(int modelId, CancellationToken cancellationToken = default);
        Task ApplyFlagsAsync(int modelId, CancellationToken cancellationToken = default);
    }

    public sealed class DataQualityService : IDataQualityService
    {
        private readonly AppDbContext _db;

        public DataQualityService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<DataQualityReport> AnalyzeModelAsync(int modelId, CancellationToken cancellationToken = default)
        {
            var measurements = await _db.Measurements.AsNoTracking()
                .Where(item => item.ModelId == modelId)
                .OrderBy(item => item.WellId).ThenBy(item => item.Date)
                .ToListAsync(cancellationToken);

            var issues = new List<DataQualityIssue>();
            foreach (var group in measurements.GroupBy(item => item.WellId))
            {
                var ordered = group.OrderBy(item => item.Date).ToList();
                for (var i = 1; i < ordered.Count; i++)
                {
                    if (ordered[i].Date.Date == ordered[i - 1].Date.Date)
                    {
                        issues.Add(new DataQualityIssue
                        {
                            WellId = group.Key,
                            Date = ordered[i].Date,
                            Kind = MeasurementQualityFlags.Duplicate,
                            Message = "Дубликат даты замера",
                            MeasurementId = ordered[i].Id
                        });
                    }

                    var gap = (ordered[i].Date.Date - ordered[i - 1].Date.Date).TotalDays;
                    if (gap > 1)
                    {
                        issues.Add(new DataQualityIssue
                        {
                            WellId = group.Key,
                            Date = ordered[i - 1].Date.AddDays(1),
                            Kind = MeasurementQualityFlags.Gap,
                            Message = $"Пропуск {gap - 1:0} сут"
                        });
                    }
                }

                if (ordered.Count >= 5)
                {
                    var mean = ordered.Average(item => item.OilRate);
                    var variance = ordered.Average(item => Math.Pow(item.OilRate - mean, 2));
                    var std = Math.Sqrt(variance);
                    if (std > 1e-6)
                    {
                        foreach (var item in ordered)
                        {
                            var z = Math.Abs((item.OilRate - mean) / std);
                            if (z > 3)
                            {
                                issues.Add(new DataQualityIssue
                                {
                                    WellId = group.Key,
                                    Date = item.Date,
                                    Kind = MeasurementQualityFlags.Outlier,
                                    Message = $"Выброс Qн z={z:0.0}",
                                    MeasurementId = item.Id
                                });
                            }
                        }
                    }
                }
            }

            return new DataQualityReport
            {
                Issues = issues,
                GapCount = issues.Count(item => item.Kind == MeasurementQualityFlags.Gap),
                DuplicateCount = issues.Count(item => item.Kind == MeasurementQualityFlags.Duplicate),
                OutlierCount = issues.Count(item => item.Kind == MeasurementQualityFlags.Outlier)
            };
        }

        public async Task ApplyFlagsAsync(int modelId, CancellationToken cancellationToken = default)
        {
            var report = await AnalyzeModelAsync(modelId, cancellationToken);
            var byId = report.Issues
                .Where(item => item.MeasurementId.HasValue)
                .GroupBy(item => item.MeasurementId!.Value)
                .ToDictionary(group => group.Key, group => string.Join(",", group.Select(item => item.Kind).Distinct()));

            if (byId.Count == 0)
                return;

            var rows = await _db.Measurements
                .Where(item => item.ModelId == modelId && byId.Keys.Contains(item.Id))
                .ToListAsync(cancellationToken);

            foreach (var row in rows)
            {
                var flags = byId[row.Id];
                if (row.QualityFlags.Contains(MeasurementQualityFlags.Manual, StringComparison.OrdinalIgnoreCase))
                    flags = string.Join(",", new[] { MeasurementQualityFlags.Manual }.Concat(flags.Split(',', StringSplitOptions.RemoveEmptyEntries)).Distinct());
                row.QualityFlags = flags;
            }

            await _db.SaveChangesAsync(cancellationToken);
        }
    }
}

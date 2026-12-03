using GTM.Data;
using GTM.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages.Constructor
{
    public class IndexModel : PageModel
    {
        private readonly AppDbContext _db;

        public IndexModel(AppDbContext db)
        {
            _db = db;
        }

        [BindProperty(SupportsGet = true)]
        public string? Q { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Status { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? ModelId { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Tag { get; set; }

        [BindProperty(SupportsGet = true)]
        public string Sort { get; set; } = "date_desc";

        public List<JobCard> Jobs { get; private set; } = new();
        public List<ModelOption> ModelOptions { get; private set; } = new();
        public List<string> AvailableTags { get; private set; } = new();
        public List<string> StatusOptions { get; private set; } = new();
        public bool FiltersOpen { get; private set; }

        public async Task OnGetAsync(CancellationToken cancellationToken)
        {
            FiltersOpen = Request.Query.ContainsKey("filters")
                          || !string.IsNullOrWhiteSpace(Q)
                          || !string.IsNullOrWhiteSpace(Status)
                          || ModelId.HasValue
                          || !string.IsNullOrWhiteSpace(Tag);

            try
            {
                var jobsQuery = _db.ConstructorJobs
                    .AsNoTracking()
                    .Include(job => job.Model)
                    .AsQueryable();

                if (!string.IsNullOrWhiteSpace(Q))
                {
                    var term = Q.Trim();
                    jobsQuery = jobsQuery.Where(job =>
                        job.Name.Contains(term)
                        || (job.Comment != null && job.Comment.Contains(term))
                        || (job.Model != null && job.Model.Name.Contains(term))
                        || (job.Model != null && job.Model.FieldName != null && job.Model.FieldName.Contains(term)));
                }

                if (!string.IsNullOrWhiteSpace(Status))
                    jobsQuery = jobsQuery.Where(job => job.Status == Status);

                if (ModelId.HasValue)
                    jobsQuery = jobsQuery.Where(job => job.ModelId == ModelId.Value);

                if (!string.IsNullOrWhiteSpace(Tag))
                {
                    var tag = Tag.Trim();
                    var statusCode = StatusCodeFromLabel(tag);
                    jobsQuery = jobsQuery.Where(job =>
                        job.Status == tag
                        || job.Status == statusCode
                        || (job.Model != null && job.Model.FieldName == tag)
                        || (job.Model != null && job.Model.GroupName == tag));
                }

                jobsQuery = Sort switch
                {
                    "date_asc" => jobsQuery.OrderBy(job => job.AsOfDate).ThenBy(job => job.Name),
                    "name_asc" => jobsQuery.OrderBy(job => job.Name),
                    "name_desc" => jobsQuery.OrderByDescending(job => job.Name),
                    "created_asc" => jobsQuery.OrderBy(job => job.CreatedAt),
                    "created_desc" => jobsQuery.OrderByDescending(job => job.CreatedAt),
                    _ => jobsQuery.OrderByDescending(job => job.AsOfDate).ThenByDescending(job => job.CreatedAt)
                };

                var jobs = await jobsQuery.ToListAsync(cancellationToken);
                var modelIds = jobs.Select(job => job.ModelId).Distinct().ToList();

                var wellCounts = await _db.Wells.AsNoTracking()
                    .Where(well => modelIds.Contains(well.ModelId)
                                   && (well.WellType == "WELL" || well.WellType == "Oil" || well.WellType == "Gas"))
                    .GroupBy(well => well.ModelId)
                    .Select(group => new { ModelId = group.Key, Count = group.Count() })
                    .ToDictionaryAsync(item => item.ModelId, item => item.Count, cancellationToken);

                var plastCounts = await _db.Plasts.AsNoTracking()
                    .Where(plast => modelIds.Contains(plast.ModelId))
                    .GroupBy(plast => plast.ModelId)
                    .Select(group => new { ModelId = group.Key, Count = group.Count() })
                    .ToDictionaryAsync(item => item.ModelId, item => item.Count, cancellationToken);

                Jobs = jobs.Select(job => new JobCard
                {
                    Job = job,
                    WellCount = wellCounts.GetValueOrDefault(job.ModelId),
                    PlastCount = plastCounts.GetValueOrDefault(job.ModelId),
                    Tags = BuildTags(job)
                }).ToList();

                ModelOptions = await _db.GtmModels.AsNoTracking()
                    .OrderBy(model => model.Name)
                    .Select(model => new ModelOption { Id = model.Id, Name = model.Name })
                    .ToListAsync(cancellationToken);

                StatusOptions = await _db.ConstructorJobs.AsNoTracking()
                    .Select(job => job.Status)
                    .Distinct()
                    .OrderBy(status => status)
                    .ToListAsync(cancellationToken);

                AvailableTags = (await _db.GtmModels.AsNoTracking().ToListAsync(cancellationToken))
                    .SelectMany(model => new[] { model.FieldName, model.GroupName })
                    .Where(tag => !string.IsNullOrWhiteSpace(tag))
                    .Select(tag => tag!.Trim())
                    .Concat(StatusOptions.Select(StatusTitle))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(tag => tag)
                    .ToList();
            }
            catch (Exception)
            {
                Jobs = new();
            }
        }

        public string SortLink(string sort) =>
            BuildLink(new Dictionary<string, string?>
            {
                ["sort"] = sort,
                ["q"] = Q,
                ["status"] = Status,
                ["modelId"] = ModelId?.ToString(),
                ["tag"] = Tag,
                ["filters"] = FiltersOpen ? "1" : null
            });

        public string TagLink(string tag) =>
            BuildLink(new Dictionary<string, string?>
            {
                ["sort"] = Sort,
                ["q"] = Q,
                ["status"] = Status,
                ["modelId"] = ModelId?.ToString(),
                ["tag"] = string.Equals(Tag, tag, StringComparison.OrdinalIgnoreCase) ? null : tag,
                ["filters"] = "1"
            });

        public string ClearFiltersLink() =>
            BuildLink(new Dictionary<string, string?> { ["sort"] = Sort });

        public string FiltersToggleLink() =>
            FiltersOpen
                ? ClearFiltersLink()
                : BuildLink(new Dictionary<string, string?>
                {
                    ["sort"] = Sort,
                    ["filters"] = "1"
                });

        public string StatusTitle(string status) => status switch
        {
            "InProgress" => "В работе",
            "Done" => "Завершён",
            "Paused" => "Приостановлен",
            _ => status
        };

        private static List<string> BuildTags(ConstructorJob job)
        {
            var tags = new List<string>();
            if (!string.IsNullOrWhiteSpace(job.Model?.FieldName))
                tags.Add(job.Model.FieldName.Trim());
            if (!string.IsNullOrWhiteSpace(job.Model?.GroupName))
                tags.Add(job.Model.GroupName.Trim());
            return tags.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static string StatusCodeFromLabel(string tag) => tag switch
        {
            "В работе" => "InProgress",
            "Завершён" => "Done",
            "Приостановлен" => "Paused",
            _ => tag
        };

        private string BuildLink(Dictionary<string, string?> values)
        {
            var parts = values
                .Where(item => !string.IsNullOrWhiteSpace(item.Value))
                .Select(item => $"{item.Key}={Uri.EscapeDataString(item.Value!)}");
            var query = string.Join("&", parts);
            return string.IsNullOrEmpty(query) ? "/constructor" : "/constructor?" + query;
        }

        public sealed class JobCard
        {
            public ConstructorJob Job { get; init; } = new();
            public int WellCount { get; init; }
            public int PlastCount { get; init; }
            public List<string> Tags { get; init; } = new();
        }

        public sealed class ModelOption
        {
            public int Id { get; init; }
            public string Name { get; init; } = string.Empty;
        }
    }
}

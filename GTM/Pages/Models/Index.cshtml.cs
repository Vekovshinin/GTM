using GTM.Data;
using GTM.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages.Models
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
        public string? Field { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Group { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Tag { get; set; }

        [BindProperty(SupportsGet = true)]
        public string Sort { get; set; } = "date_desc";

        public List<ModelCard> Items { get; private set; } = new();
        public int GroupCount { get; private set; }
        public List<string> Fields { get; private set; } = new();
        public List<string> Groups { get; private set; } = new();
        public List<string> AvailableTags { get; private set; } = new();
        public bool FiltersOpen { get; private set; }

        public async Task OnGetAsync(CancellationToken cancellationToken)
        {
            FiltersOpen = Request.Query.ContainsKey("filters")
                          || !string.IsNullOrWhiteSpace(Q)
                          || !string.IsNullOrWhiteSpace(Field)
                          || !string.IsNullOrWhiteSpace(Group)
                          || !string.IsNullOrWhiteSpace(Tag);

            try
            {
                var query = _db.GtmModels.AsNoTracking().AsQueryable();

                if (!string.IsNullOrWhiteSpace(Q))
                {
                    var term = Q.Trim();
                    query = query.Where(model =>
                        model.Name.Contains(term)
                        || (model.FieldName != null && model.FieldName.Contains(term))
                        || (model.GroupName != null && model.GroupName.Contains(term))
                        || (model.Comment != null && model.Comment.Contains(term)));
                }

                if (!string.IsNullOrWhiteSpace(Field))
                    query = query.Where(model => model.FieldName == Field);
                if (!string.IsNullOrWhiteSpace(Group))
                    query = query.Where(model => model.GroupName == Group);
                if (!string.IsNullOrWhiteSpace(Tag))
                {
                    var tag = Tag.Trim();
                    query = query.Where(model => model.FieldName == tag || model.GroupName == tag || model.Status == tag);
                }

                query = Sort switch
                {
                    "date_asc" => query.OrderBy(model => model.AsOfDate).ThenBy(model => model.Name),
                    "name_asc" => query.OrderBy(model => model.Name),
                    "name_desc" => query.OrderByDescending(model => model.Name),
                    "created_asc" => query.OrderBy(model => model.CreatedAt),
                    "created_desc" => query.OrderByDescending(model => model.CreatedAt),
                    _ => query.OrderByDescending(model => model.AsOfDate).ThenByDescending(model => model.CreatedAt)
                };

                var models = await query.ToListAsync(cancellationToken);
                var modelIds = models.Select(model => model.Id).ToList();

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

                var fileCounts = await _db.ModelFiles.AsNoTracking()
                    .Where(file => modelIds.Contains(file.ModelId))
                    .GroupBy(file => file.ModelId)
                    .Select(group => new { ModelId = group.Key, Count = group.Count() })
                    .ToDictionaryAsync(item => item.ModelId, item => item.Count, cancellationToken);

                Items = models.Select(model => new ModelCard
                {
                    Model = model,
                    WellCount = wellCounts.GetValueOrDefault(model.Id),
                    PlastCount = plastCounts.GetValueOrDefault(model.Id),
                    FileCount = fileCounts.GetValueOrDefault(model.Id),
                    Tags = BuildTags(model)
                }).ToList();

                var all = await _db.GtmModels.AsNoTracking().ToListAsync(cancellationToken);
                Fields = all.Select(model => model.FieldName).Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value!).Distinct().OrderBy(value => value).ToList();
                Groups = all.Select(model => model.GroupName).Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value!).Distinct().OrderBy(value => value).ToList();
                AvailableTags = Fields.Concat(Groups).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(tag => tag).ToList();
                GroupCount = all.Select(model => model.GroupName ?? model.FieldName ?? "без группы").Distinct().Count();
            }
            catch (Exception)
            {
                Items = new();
            }
        }

        public string SortLink(string sort) =>
            BuildLink(new Dictionary<string, string?>
            {
                ["sort"] = sort,
                ["q"] = Q,
                ["field"] = Field,
                ["group"] = Group,
                ["tag"] = Tag,
                ["filters"] = FiltersOpen ? "1" : null
            });

        public string TagLink(string tag) =>
            BuildLink(new Dictionary<string, string?>
            {
                ["sort"] = Sort,
                ["q"] = Q,
                ["field"] = Field,
                ["group"] = Group,
                ["tag"] = string.Equals(Tag, tag, StringComparison.OrdinalIgnoreCase) ? null : tag,
                ["filters"] = "1"
            });

        public string ClearFiltersLink() => BuildLink(new Dictionary<string, string?> { ["sort"] = Sort });

        public string FiltersToggleLink() =>
            FiltersOpen
                ? ClearFiltersLink()
                : BuildLink(new Dictionary<string, string?> { ["sort"] = Sort, ["filters"] = "1" });

        private static List<string> BuildTags(GtmModel model)
        {
            var tags = new List<string>();
            if (!string.IsNullOrWhiteSpace(model.FieldName)) tags.Add(model.FieldName.Trim());
            if (!string.IsNullOrWhiteSpace(model.GroupName)) tags.Add(model.GroupName.Trim());
            return tags.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private string BuildLink(Dictionary<string, string?> values)
        {
            var parts = values
                .Where(item => !string.IsNullOrWhiteSpace(item.Value))
                .Select(item => $"{item.Key}={Uri.EscapeDataString(item.Value!)}");
            var query = string.Join("&", parts);
            return string.IsNullOrEmpty(query) ? "/models" : "/models?" + query;
        }

        public sealed class ModelCard
        {
            public GtmModel Model { get; init; } = new();
            public int WellCount { get; init; }
            public int PlastCount { get; init; }
            public int FileCount { get; init; }
            public List<string> Tags { get; init; } = new();
        }
    }
}

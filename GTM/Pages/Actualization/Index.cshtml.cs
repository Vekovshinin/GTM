using GTM.Data;
using GTM.Models;
using GTM.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages.Actualization
{
    public class IndexModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IDataQualityService _quality;
        private readonly IGtmCandidateService _candidates;

        public IndexModel(AppDbContext db, IDataQualityService quality, IGtmCandidateService candidates)
        {
            _db = db;
            _quality = quality;
            _candidates = candidates;
        }

        [BindProperty(SupportsGet = true)]
        public int? ModelId { get; set; }

        public List<GtmModel> Models { get; private set; } = new();
        public DataQualityReport? Quality { get; private set; }
        public IReadOnlyList<GtmCandidate> Candidates { get; private set; } = Array.Empty<GtmCandidate>();
        public string? Saved { get; private set; }
        public int ConstructorJobId { get; private set; }

        public async Task OnGetAsync(CancellationToken cancellationToken)
        {
            Models = await _db.GtmModels.AsNoTracking().OrderBy(model => model.Name).ToListAsync(cancellationToken);
            ModelId ??= Models.FirstOrDefault()?.Id;
            if (!ModelId.HasValue)
                return;
            Quality = await _quality.AnalyzeModelAsync(ModelId.Value, cancellationToken);
            Candidates = await _candidates.RankAsync(ModelId.Value, cancellationToken);
            ConstructorJobId = await _db.ConstructorJobs.AsNoTracking()
                .Where(job => job.ModelId == ModelId.Value)
                .OrderByDescending(job => job.AsOfDate)
                .Select(job => job.Id)
                .FirstOrDefaultAsync(cancellationToken);
            Saved = TempData["Saved"] as string;
        }

        public async Task<IActionResult> OnPostMarkAsync(int modelId, CancellationToken cancellationToken)
        {
            await _quality.ApplyFlagsAsync(modelId, cancellationToken);
            TempData["Saved"] = "Проблемные замеры отмечены. Их можно открыть и поправить.";
            return Redirect($"/actualization?modelId={modelId}");
        }
    }
}

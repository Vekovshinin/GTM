using System.ComponentModel.DataAnnotations;
using GTM.Data;
using GTM.Models;
using GTM.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages.Plans
{
    public class DetailsModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IGtmEffectService _effect;
        private readonly IGtmCandidateService _candidates;
        private readonly ICurrentUser _user;

        public DetailsModel(AppDbContext db, IGtmEffectService effect, IGtmCandidateService candidates, ICurrentUser user)
        {
            _db = db;
            _effect = effect;
            _candidates = candidates;
            _user = user;
        }

        public InterventionProgram Program { get; private set; } = new();
        public List<Well> Wells { get; private set; } = new();
        public List<Plast> Plasts { get; private set; } = new();
        public IReadOnlyList<GtmCandidate> Candidates { get; private set; } = Array.Empty<GtmCandidate>();
        public GtmEffectResult? Effect { get; private set; }
        public List<ProposedWork> Proposal { get; private set; } = new();
        public string RecommendMode { get; private set; } = string.Empty;
        public DateTime PlanStart { get; private set; }
        public int ConstructorJobId { get; private set; }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        [BindProperty]
        public List<ProposedWork> Draft { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(int id, int? effectId, string? recommend, CancellationToken cancellationToken)
        {
            if (!await LoadAsync(id, cancellationToken))
                return NotFound();
            if (effectId.HasValue)
            {
                var item = Program.Items.FirstOrDefault(x => x.Id == effectId);
                if (item?.WellId != null)
                    Effect = await _effect.EvaluateAsync(Program.ModelId, item.WellId, item, 90, cancellationToken);
            }

            if (recommend is "view" or "edit")
            {
                RecommendMode = recommend;
                Proposal = BuildProposal();
            }
            return Page();
        }

        public async Task<IActionResult> OnPostAcceptAsync(int id, CancellationToken cancellationToken)
        {
            if (!await LoadAsync(id, cancellationToken))
                return NotFound();
            await SaveProposalAsync(BuildProposal(), cancellationToken);
            return Redirect($"/plans/{id}");
        }

        public async Task<IActionResult> OnPostSaveDraftAsync(int id, CancellationToken cancellationToken)
        {
            if (!await LoadAsync(id, cancellationToken))
                return NotFound();
            await SaveProposalAsync(Draft.Where(item => !string.IsNullOrWhiteSpace(item.WellId)).ToList(), cancellationToken);
            return Redirect($"/plans/{id}");
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id, int itemId, CancellationToken cancellationToken)
        {
            var item = await _db.GtmInterventions
                .FirstOrDefaultAsync(row => row.Id == itemId && row.ProgramId == id, cancellationToken);
            if (item != null)
            {
                _db.GtmInterventions.Remove(item);
                await _db.SaveChangesAsync(cancellationToken);
            }

            return Redirect($"/plans/{id}");
        }

        public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
        {
            if (!await LoadAsync(id, cancellationToken))
                return NotFound();

            _db.GtmInterventions.Add(new GtmIntervention
            {
                ModelId = Program.ModelId,
                ProgramId = Program.Id,
                WellId = string.IsNullOrWhiteSpace(Input.WellId) ? null : Input.WellId,
                PlastId = string.IsNullOrWhiteSpace(Input.PlastId) ? null : Input.PlastId,
                Type = Input.Type,
                Status = GtmInterventionStatuses.Planned,
                PlannedDate = DateTime.SpecifyKind(Input.PlannedDate.Date, DateTimeKind.Utc),
                ExpectedOilGain = Input.ExpectedOilGain,
                EffectDecayDays = Input.EffectDecayDays <= 0 ? 180 : Input.EffectDecayDays,
                Comment = Input.Comment,
                CreatedBy = _user.DisplayName,
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(cancellationToken);
            return Redirect($"/plans/{id}");
        }

        private async Task<bool> LoadAsync(int id, CancellationToken cancellationToken)
        {
            var program = await _db.InterventionPrograms
                .Include(item => item.Model)
                .Include(item => item.Items)
                .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (program == null)
                return false;
            Program = program;
            Wells = await _db.Wells.AsNoTracking().Where(well => well.ModelId == program.ModelId).OrderBy(well => well.Id).ToListAsync(cancellationToken);
            Plasts = await _db.Plasts.AsNoTracking().Where(plast => plast.ModelId == program.ModelId).OrderBy(plast => plast.Id).ToListAsync(cancellationToken);
            Candidates = await _candidates.RankAsync(program.ModelId, cancellationToken);
            var lastMeasure = await _db.Measurements.AsNoTracking()
                .Where(item => item.ModelId == program.ModelId)
                .MaxAsync(item => (DateTime?)item.Date, cancellationToken);
            PlanStart = (lastMeasure ?? program.CreatedAt).Date.AddDays(14);
            Input.PlannedDate = PlanStart;
            ConstructorJobId = await _db.ConstructorJobs.AsNoTracking()
                .Where(job => job.ModelId == program.ModelId)
                .OrderByDescending(job => job.AsOfDate)
                .Select(job => job.Id)
                .FirstOrDefaultAsync(cancellationToken);
            return true;
        }

        private List<ProposedWork> BuildProposal()
        {
            var taken = Program.Items
                .Select(item => item.WellId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var date = PlanStart == default ? DateTime.UtcNow.Date.AddDays(14) : PlanStart.Date;
            var list = new List<ProposedWork>();
            foreach (var candidate in Candidates.Where(item => !taken.Contains(item.WellId)).Take(8))
            {
                list.Add(new ProposedWork
                {
                    WellId = candidate.WellId,
                    WellName = candidate.WellName,
                    PlastId = candidate.PlastId,
                    Type = candidate.SuggestedType,
                    PlannedDate = date,
                    ExpectedOilGain = candidate.SuggestedGain,
                    EffectDays = candidate.EffectDays,
                    Reason = candidate.Reason + " " + candidate.SuggestionNote
                });
                date = date.AddDays(7);
            }

            return list;
        }

        private async Task SaveProposalAsync(IReadOnlyList<ProposedWork> items, CancellationToken cancellationToken)
        {
            foreach (var item in items)
            {
                _db.GtmInterventions.Add(new GtmIntervention
                {
                    ModelId = Program.ModelId,
                    ProgramId = Program.Id,
                    WellId = item.WellId,
                    PlastId = string.IsNullOrWhiteSpace(item.PlastId) ? null : item.PlastId,
                    Type = string.IsNullOrWhiteSpace(item.Type) ? GtmInterventionTypes.Opz : item.Type,
                    Status = GtmInterventionStatuses.Planned,
                    PlannedDate = DateTime.SpecifyKind(item.PlannedDate.Date, DateTimeKind.Utc),
                    ExpectedOilGain = item.ExpectedOilGain,
                    EffectDecayDays = item.EffectDays <= 0 ? 180 : item.EffectDays,
                    Comment = item.Reason,
                    CreatedBy = _user.DisplayName,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        public sealed class ProposedWork
        {
            public string WellId { get; set; } = string.Empty;
            public string WellName { get; set; } = string.Empty;
            public string? PlastId { get; set; }
            public string Type { get; set; } = GtmInterventionTypes.Opz;
            public DateTime PlannedDate { get; set; }
            public double ExpectedOilGain { get; set; }
            public int EffectDays { get; set; } = 180;
            public string Reason { get; set; } = string.Empty;
        }

        public string WellTitle(string? id)
        {
            var well = Wells.FirstOrDefault(item => item.Id == id);
            if (well == null)
                return id ?? "—";
            return string.IsNullOrWhiteSpace(well.Name) ? well.Id : well.Name;
        }

        public string PlastTitle(string? id)
        {
            var plast = Plasts.FirstOrDefault(item => item.Id == id);
            if (plast == null)
                return string.IsNullOrWhiteSpace(id) ? "—" : id;
            return string.IsNullOrWhiteSpace(plast.Name) ? plast.Id : plast.Name;
        }

        public IEnumerable<Well> AddableWells => Wells.Where(well => IsProducer(well) || IsInjector(well));

        private static bool IsProducer(Well well) =>
            well.WellType is "WELL" or "Oil" or "Gas" or "Producer";

        private static bool IsInjector(Well well)
        {
            var type = well.WellType ?? string.Empty;
            return type.Contains("INJ", StringComparison.OrdinalIgnoreCase)
                   || type.Contains("Injection", StringComparison.OrdinalIgnoreCase);
        }

        public sealed class InputModel
        {
            public string? WellId { get; set; }
            public string? PlastId { get; set; }
            public string Type { get; set; } = GtmInterventionTypes.Grp;
            public DateTime PlannedDate { get; set; }
            public double ExpectedOilGain { get; set; } = 5;
            public int EffectDecayDays { get; set; } = 180;
            public string? Comment { get; set; }
        }
    }
}

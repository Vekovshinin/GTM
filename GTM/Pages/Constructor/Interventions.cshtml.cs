using System.ComponentModel.DataAnnotations;
using GTM.Data;
using GTM.Models;
using GTM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages.Constructor
{
    [Authorize]
    public class InterventionsModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IGtmEffectService _effect;
        private readonly IGtmCandidateService _candidates;
        private readonly ICurrentUser _user;

        public InterventionsModel(
            AppDbContext db,
            IGtmEffectService effect,
            IGtmCandidateService candidates,
            ICurrentUser user)
        {
            _db = db;
            _effect = effect;
            _candidates = candidates;
            _user = user;
        }

        public ConstructorJob Job { get; private set; } = new();
        public List<GtmIntervention> Items { get; private set; } = new();
        public List<Well> Wells { get; private set; } = new();
        public List<Plast> Plasts { get; private set; } = new();
        public IReadOnlyList<GtmCandidate> Candidates { get; private set; } = Array.Empty<GtmCandidate>();
        public GtmEffectResult? Effect { get; private set; }
        public int? EffectId { get; private set; }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public bool CanEdit => _user.IsInRole(AppRoles.Admin, AppRoles.Engineer, AppRoles.Manager);

        public async Task<IActionResult> OnGetAsync(int id, int? effectId, CancellationToken cancellationToken)
        {
            var job = await _db.ConstructorJobs.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (job == null)
                return NotFound();
            var program = await _db.InterventionPrograms.AsNoTracking()
                .Where(item => item.ModelId == job.ModelId)
                .OrderByDescending(item => item.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (program == null)
                return Redirect($"/plans/create?modelId={job.ModelId}");
            var url = $"/plans/{program.Id}";
            if (effectId.HasValue)
                url += $"?effectId={effectId.Value}";
            return Redirect(url);
        }

        public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
        {
            if (!_user.IsInRole(AppRoles.Admin, AppRoles.Engineer))
                return Forbid();
            if (!await LoadAsync(id, cancellationToken))
                return NotFound();
            if (!ModelState.IsValid)
                return Page();

            var entity = new GtmIntervention
            {
                ModelId = Job.ModelId,
                JobId = Job.Id,
                WellId = string.IsNullOrWhiteSpace(Input.WellId) ? null : Input.WellId,
                PlastId = string.IsNullOrWhiteSpace(Input.PlastId) ? null : Input.PlastId,
                Type = Input.Type,
                Status = Input.Status,
                PlannedDate = DateTime.SpecifyKind(Input.PlannedDate.Date, DateTimeKind.Utc),
                CompletedDate = Input.CompletedDate.HasValue
                    ? DateTime.SpecifyKind(Input.CompletedDate.Value.Date, DateTimeKind.Utc)
                    : null,
                ExpectedOilGain = Input.ExpectedOilGain,
                ActualOilGain = Input.ActualOilGain,
                EffectDecayDays = Input.EffectDecayDays <= 0 ? 180 : Input.EffectDecayDays,
                Comment = Input.Comment,
                CreatedBy = _user.DisplayName,
                CreatedAt = DateTime.UtcNow
            };
            _db.GtmInterventions.Add(entity);
            await _db.SaveChangesAsync(cancellationToken);
            return Redirect($"/constructor/{id}/plans");
        }

        private async Task<bool> LoadAsync(int id, CancellationToken cancellationToken)
        {
            var job = await _db.ConstructorJobs.AsNoTracking()
                .Include(item => item.Model)
                .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (job == null)
                return false;

            Job = job;
            Items = await _db.GtmInterventions.AsNoTracking()
                .Where(item => item.ModelId == job.ModelId)
                .OrderByDescending(item => item.PlannedDate)
                .ToListAsync(cancellationToken);
            Wells = await _db.Wells.AsNoTracking()
                .Where(well => well.ModelId == job.ModelId)
                .OrderBy(well => well.Id)
                .ToListAsync(cancellationToken);
            Plasts = await _db.Plasts.AsNoTracking()
                .Where(plast => plast.ModelId == job.ModelId)
                .OrderBy(plast => plast.Id)
                .ToListAsync(cancellationToken);
            Candidates = await _candidates.RankAsync(job.ModelId, cancellationToken);
            Input.PlannedDate = DateTime.UtcNow.Date;
            return true;
        }

        public static string StatusTitle(string status) => status switch
        {
            GtmInterventionStatuses.Planned => "План",
            GtmInterventionStatuses.InProgress => "В работе",
            GtmInterventionStatuses.Done => "Выполнено",
            GtmInterventionStatuses.Cancelled => "Отменено",
            _ => status
        };

        public sealed class InputModel
        {
            public string? WellId { get; set; }
            public string? PlastId { get; set; }
            [Required] public string Type { get; set; } = GtmInterventionTypes.Grp;
            public string Status { get; set; } = GtmInterventionStatuses.Planned;
            public DateTime PlannedDate { get; set; }
            public DateTime? CompletedDate { get; set; }
            public double ExpectedOilGain { get; set; } = 5;
            public double? ActualOilGain { get; set; }
            public int EffectDecayDays { get; set; } = 180;
            public string? Comment { get; set; }
        }
    }
}

using GTM.Data;
using GTM.Models;
using GTM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages.Constructor
{
    [Authorize(Policy = "CanEditGeology")]
    public class WellEditModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly ICurrentUser _user;

        public WellEditModel(AppDbContext db, ICurrentUser user)
        {
            _db = db;
            _user = user;
        }

        [BindProperty]
        public string WellId { get; set; } = string.Empty;

        [BindProperty]
        public string FundStatus { get; set; } = WellFundStatuses.Active;

        [BindProperty]
        public double DowntimeDays { get; set; }

        [BindProperty]
        public double CalendarDays { get; set; } = 30;

        public ConstructorJob Job { get; private set; } = new();
        public Well? Well { get; private set; }

        public async Task<IActionResult> OnGetAsync(int id, string wellId, CancellationToken cancellationToken)
        {
            if (!await LoadAsync(id, wellId, cancellationToken))
                return NotFound();
            FundStatus = Well!.FundStatus;
            DowntimeDays = Well.DowntimeDays;
            CalendarDays = Well.CalendarDays;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
        {
            if (!await LoadAsync(id, WellId, cancellationToken))
                return NotFound();

            var entity = await _db.Wells.FirstAsync(well => well.ModelId == Job.ModelId && well.Id == WellId, cancellationToken);
            entity.FundStatus = FundStatus;
            entity.DowntimeDays = Math.Max(0, DowntimeDays);
            entity.CalendarDays = Math.Max(1, CalendarDays);
            entity.Status = FundStatus == WellFundStatuses.Active ? "Active" : "Inactive";
            await _db.SaveChangesAsync(cancellationToken);
            return Redirect($"/constructor/{id}/data?mode=objects");
        }

        private async Task<bool> LoadAsync(int id, string wellId, CancellationToken cancellationToken)
        {
            var job = await _db.ConstructorJobs.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (job == null)
                return false;
            Job = job;
            WellId = wellId;
            Well = await _db.Wells.AsNoTracking()
                .FirstOrDefaultAsync(well => well.ModelId == job.ModelId && well.Id == wellId, cancellationToken);
            return Well != null;
        }
    }
}

using GTM.Data;
using GTM.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages.Constructor
{
    public class SettingsModel : PageModel
    {
        private readonly AppDbContext _db;

        public SettingsModel(AppDbContext db)
        {
            _db = db;
        }

        public string JobName { get; private set; } = string.Empty;

        [BindProperty]
        public AnalysisSettings Input { get; set; } = new();

        [BindProperty]
        public string? ReturnUrl { get; set; }

        public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
        {
            var job = await _db.ConstructorJobs.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (job == null)
                return NotFound();
            JobName = job.Name;
            Input = AnalysisSettings.Parse(job.AnalysisSettingsJson);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
        {
            var job = await _db.ConstructorJobs.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (job == null)
                return NotFound();

            if (Input.ForecastMethodKeys.Count == 0)
                Input.ForecastMethodKeys.Add(ForecastMethods.ArpsModified);
            Input.Horizon = Math.Clamp(Input.Horizon, 1, 365);
            Input.MaWindow = Math.Clamp(Input.MaWindow, 2, 60);
            Input.AnomalyPercent = Math.Clamp(Input.AnomalyPercent, 1, 100);
            Input.TerminalDeclinePerYear = Math.Clamp(Input.TerminalDeclinePerYear, 0.02, 0.3);
            job.AnalysisSettingsJson = Input.ToJson();
            job.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
                return Redirect(ReturnUrl);
            JobName = job.Name;
            TempData["Saved"] = "1";
            return Page();
        }
    }
}

using GTM.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages
{
    public class RetroModel : PageModel
    {
        private readonly AppDbContext _db;

        public RetroModel(AppDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
        {
            var jobId = await _db.ConstructorJobs
                .OrderByDescending(job => job.Id)
                .Select(job => (int?)job.Id)
                .FirstOrDefaultAsync(cancellationToken);

            return jobId == null
                ? Redirect("/constructor")
                : Redirect($"/constructor/{jobId}/retro");
        }
    }
}

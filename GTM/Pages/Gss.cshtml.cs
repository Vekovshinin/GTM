using GTM.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages
{
    public class GssModel : PageModel
    {
        private readonly AppDbContext _db;

        public GssModel(AppDbContext db)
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
                : Redirect($"/constructor/{jobId}/data?mode=map");
        }
    }
}

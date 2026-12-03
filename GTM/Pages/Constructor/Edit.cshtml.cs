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
    [Authorize(Policy = "CanManageStatus")]
    public class EditModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly ICurrentUser _user;

        public EditModel(AppDbContext db, ICurrentUser user)
        {
            _db = db;
            _user = user;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
        {
            var job = await _db.ConstructorJobs.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (job == null)
                return NotFound();

            Input = new InputModel
            {
                Id = job.Id,
                Name = job.Name,
                AsOfDate = job.AsOfDate.Date,
                Comment = job.Comment,
                Status = job.Status
            };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return Page();

            var job = await _db.ConstructorJobs.FirstOrDefaultAsync(item => item.Id == Input.Id, cancellationToken);
            if (job == null)
                return NotFound();

            job.Name = Input.Name.Trim();
            job.AsOfDate = DateTime.SpecifyKind(Input.AsOfDate.Date, DateTimeKind.Utc);
            job.Comment = string.IsNullOrWhiteSpace(Input.Comment) ? null : Input.Comment.Trim();
            job.Status = Input.Status;
            job.UpdatedBy = _user.DisplayName;
            job.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
            return Redirect($"/constructor/{job.Id}/data");
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
        {
            if (!_user.IsInRole(AppRoles.Admin, AppRoles.Engineer))
                return Forbid();

            var job = await _db.ConstructorJobs.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (job == null)
                return NotFound();
            _db.ConstructorJobs.Remove(job);
            await _db.SaveChangesAsync(cancellationToken);
            return Redirect("/constructor");
        }

        public sealed class InputModel
        {
            public int Id { get; set; }
            [Required] public string Name { get; set; } = string.Empty;
            public DateTime AsOfDate { get; set; }
            public string? Comment { get; set; }
            public string Status { get; set; } = "InProgress";
        }
    }
}

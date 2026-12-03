using System.ComponentModel.DataAnnotations;
using GTM.Data;
using GTM.Models;
using GTM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages.Models
{
    [Authorize(Policy = "CanEdit")]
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
            var item = await _db.GtmModels.AsNoTracking().FirstOrDefaultAsync(model => model.Id == id, cancellationToken);
            if (item == null)
                return NotFound();

            Input = new InputModel
            {
                Id = item.Id,
                Name = item.Name,
                FieldName = item.FieldName,
                GroupName = item.GroupName,
                Status = item.Status,
                AsOfDate = item.AsOfDate.Date,
                Comment = item.Comment,
                Software = item.Software,
                Version = item.Version
            };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return Page();

            var item = await _db.GtmModels.FirstOrDefaultAsync(model => model.Id == Input.Id, cancellationToken);
            if (item == null)
                return NotFound();

            item.Name = Input.Name.Trim();
            item.FieldName = string.IsNullOrWhiteSpace(Input.FieldName) ? null : Input.FieldName.Trim();
            item.GroupName = string.IsNullOrWhiteSpace(Input.GroupName) ? null : Input.GroupName.Trim();
            item.Status = Input.Status;
            item.AsOfDate = DateTime.SpecifyKind(Input.AsOfDate.Date, DateTimeKind.Utc);
            item.Comment = string.IsNullOrWhiteSpace(Input.Comment) ? null : Input.Comment.Trim();
            item.Software = Input.Software?.Trim() ?? "GTM";
            item.Version = Input.Version?.Trim() ?? "1.0";
            item.UpdatedBy = _user.DisplayName;
            item.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
            return Redirect($"/models/{item.Id}");
        }

        public sealed class InputModel
        {
            public int Id { get; set; }
            [Required] public string Name { get; set; } = string.Empty;
            public string? FieldName { get; set; }
            public string? GroupName { get; set; }
            public string Status { get; set; } = "Loaded";
            public DateTime AsOfDate { get; set; }
            public string? Comment { get; set; }
            public string? Software { get; set; }
            public string? Version { get; set; }
        }
    }
}

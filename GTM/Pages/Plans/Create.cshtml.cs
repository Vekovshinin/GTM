using System.ComponentModel.DataAnnotations;
using GTM.Data;
using GTM.Models;
using GTM.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages.Plans
{
    public class CreateModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly ICurrentUser _user;

        public CreateModel(AppDbContext db, ICurrentUser user)
        {
            _db = db;
            _user = user;
        }

        [BindProperty, Required]
        public string Name { get; set; } = string.Empty;

        [BindProperty]
        public int? ModelId { get; set; }

        [BindProperty]
        public string? Comment { get; set; }

        public List<GtmModel> Models { get; private set; } = new();

        public async Task OnGetAsync(int? modelId, CancellationToken cancellationToken)
        {
            Models = await _db.GtmModels.AsNoTracking().OrderBy(model => model.Name).ToListAsync(cancellationToken);
            ModelId ??= modelId ?? Models.FirstOrDefault()?.Id;
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
        {
            Models = await _db.GtmModels.AsNoTracking().OrderBy(model => model.Name).ToListAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(Name) || ModelId == null)
                return Page();

            var program = new InterventionProgram
            {
                Name = Name.Trim(),
                ModelId = ModelId.Value,
                Comment = Comment,
                Status = "Draft",
                CreatedBy = _user.DisplayName,
                CreatedAt = DateTime.UtcNow
            };
            _db.InterventionPrograms.Add(program);
            await _db.SaveChangesAsync(cancellationToken);
            return Redirect($"/plans/{program.Id}");
        }
    }
}

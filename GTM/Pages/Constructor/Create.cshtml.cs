using GTM.Data;
using GTM.Models;
using GTM.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages.Constructor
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

        [BindProperty]
        public string Name { get; set; } = string.Empty;

        [BindProperty]
        public int? ModelId { get; set; }

        [BindProperty]
        public DateTime? AsOfDate { get; set; }

        [BindProperty]
        public string? Comment { get; set; }

        public List<GtmModel> Models { get; private set; } = new();
        public string? Message { get; set; }

        public async Task OnGetAsync(int? modelId, CancellationToken cancellationToken)
        {
            await LoadAsync(cancellationToken);
            ModelId ??= modelId ?? Models.FirstOrDefault()?.Id;
            AsOfDate ??= Models.FirstOrDefault(model => model.Id == ModelId)?.AsOfDate.Date
                         ?? DateTime.UtcNow.Date;
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
        {
            await LoadAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(Name) || ModelId == null || AsOfDate == null)
            {
                Message = "Заполните наименование, модель и дату актуальности.";
                return Page();
            }

            var model = Models.FirstOrDefault(item => item.Id == ModelId);
            if (model == null)
            {
                Message = "Модель не найдена. Сначала загрузите её в каталог.";
                return Page();
            }

            var job = new ConstructorJob
            {
                Name = Name.Trim(),
                ModelId = model.Id,
                AsOfDate = DateTime.SpecifyKind(AsOfDate.Value.Date, DateTimeKind.Utc),
                Comment = string.IsNullOrWhiteSpace(Comment) ? null : Comment.Trim(),
                Status = "InProgress",
                CreatedBy = _user.DisplayName,
                CreatedAt = DateTime.UtcNow
            };

            _db.ConstructorJobs.Add(job);
            await _db.SaveChangesAsync(cancellationToken);
            return Redirect($"/constructor/{job.Id}/data");
        }

        private async Task LoadAsync(CancellationToken cancellationToken)
        {
            try
            {
                Models = await _db.GtmModels
                    .AsNoTracking()
                    .OrderByDescending(model => model.CreatedAt)
                    .ToListAsync(cancellationToken);
            }
            catch (Exception)
            {
                Models = new();
            }
        }
    }
}

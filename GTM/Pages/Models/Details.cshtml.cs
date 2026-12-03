using GTM.Data;
using GTM.Models;
using GTM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages.Models
{
    public class DetailsModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly ModelImportService _import;
        private readonly IPvtService _pvt;
        private readonly ICurrentUser _user;

        public DetailsModel(AppDbContext db, ModelImportService import, IPvtService pvt, ICurrentUser user)
        {
            _db = db;
            _import = import;
            _pvt = pvt;
            _user = user;
        }

        public GtmModel Item { get; private set; } = new();
        public List<Well> Objects { get; private set; } = new();
        public string Tab { get; private set; } = "description";
        public string ObjectType { get; private set; } = "all";
        public string FileCategory { get; private set; } = "all";
        public string PvtStatus { get; private set; } = "PVT не загружен";
        public bool CanEdit => _user.IsInRole(AppRoles.Admin, AppRoles.Engineer);

        public async Task<IActionResult> OnGetAsync(int id, string? tab, string? type, string? category, CancellationToken cancellationToken)
        {
            var item = await _db.GtmModels
                .AsNoTracking()
                .Include(model => model.Files)
                .FirstOrDefaultAsync(model => model.Id == id, cancellationToken);

            if (item == null)
                return NotFound();

            Item = item;
            Tab = tab ?? "description";
            ObjectType = type ?? "all";
            FileCategory = category ?? "all";
            Objects = await _db.Wells.AsNoTracking()
                .Where(well => well.ModelId == id)
                .OrderBy(well => well.WellType).ThenBy(well => well.Id)
                .ToListAsync(cancellationToken);
            PvtStatus = _pvt.StatusLabel(await _pvt.GetAsync(id, cancellationToken));
            return Page();
        }

        public async Task<IActionResult> OnGetDownloadArchiveAsync(int id, CancellationToken cancellationToken)
        {
            var item = await _db.GtmModels.AsNoTracking().FirstOrDefaultAsync(model => model.Id == id, cancellationToken);
            if (item == null)
                return NotFound();
            var path = _import.ResolveAbsolutePath(item.ArchivePath);
            if (path == null || !System.IO.File.Exists(path))
                return NotFound("Исходный архив не найден на диске.");
            return PhysicalFile(path, "application/zip", $"{item.Name}.zip");
        }

        public async Task<IActionResult> OnGetDownloadFileAsync(int id, int fileId, CancellationToken cancellationToken)
        {
            var file = await _db.ModelFiles.AsNoTracking()
                .FirstOrDefaultAsync(item => item.ModelId == id && item.Id == fileId, cancellationToken);
            if (file == null)
                return NotFound();
            var path = _import.ResolveAbsolutePath(file.StoragePath);
            if (path == null || !System.IO.File.Exists(path))
                return NotFound("Файл не найден на диске.");
            return PhysicalFile(path, "text/csv", file.Name + file.Extension);
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
        {
            if (!_user.IsInRole(AppRoles.Admin, AppRoles.Engineer))
                return Forbid();

            var item = await _db.GtmModels
                .Include(model => model.Jobs)
                .FirstOrDefaultAsync(model => model.Id == id, cancellationToken);
            if (item == null)
                return NotFound();

            if (item.Jobs.Count > 0)
            {
                TempData["Error"] = $"Нельзя удалить модель: есть {item.Jobs.Count} процесс(ов) конструктора. Сначала удалите процессы.";
                return RedirectToPage(new { id });
            }

            _db.GtmModels.Remove(item);
            await _db.SaveChangesAsync(cancellationToken);
            return Redirect("/models");
        }
    }
}

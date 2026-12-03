using GTM.Data;
using GTM.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages.Constructor
{
    [Authorize(Policy = "CanEditGeology")]
    public class MeasurementEditModel : PageModel
    {
        private readonly AppDbContext _db;

        public MeasurementEditModel(AppDbContext db)
        {
            _db = db;
        }

        [BindProperty]
        public Measurement Input { get; set; } = new();

        public int JobId { get; private set; }

        public async Task<IActionResult> OnGetAsync(int id, int measurementId, CancellationToken cancellationToken)
        {
            JobId = id;
            var job = await _db.ConstructorJobs.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (job == null)
                return NotFound();

            var item = await _db.Measurements.AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == measurementId && m.ModelId == job.ModelId, cancellationToken);
            if (item == null)
                return NotFound();

            Input = item;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
        {
            JobId = id;
            var job = await _db.ConstructorJobs.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (job == null)
                return NotFound();

            var item = await _db.Measurements.FirstOrDefaultAsync(m => m.Id == Input.Id && m.ModelId == job.ModelId, cancellationToken);
            if (item == null)
                return NotFound();

            item.OilRate = Input.OilRate;
            item.LiquidRate = Input.LiquidRate;
            item.GasRate = Input.GasRate;
            item.WaterRate = Input.WaterRate;
            item.BHP = Input.BHP;
            item.WHP = Input.WHP;
            item.Temperature = Input.Temperature;
            var flags = item.QualityFlags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            if (!flags.Contains(MeasurementQualityFlags.Manual, StringComparer.OrdinalIgnoreCase))
                flags.Add(MeasurementQualityFlags.Manual);
            item.QualityFlags = string.Join(",", flags);
            await _db.SaveChangesAsync(cancellationToken);
            return Redirect($"/constructor/{id}/data");
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id, int measurementId, CancellationToken cancellationToken)
        {
            var job = await _db.ConstructorJobs.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (job == null)
                return NotFound();
            var item = await _db.Measurements.FirstOrDefaultAsync(m => m.Id == measurementId && m.ModelId == job.ModelId, cancellationToken);
            if (item != null)
            {
                _db.Measurements.Remove(item);
                await _db.SaveChangesAsync(cancellationToken);
            }

            return Redirect($"/constructor/{id}/data");
        }
    }
}

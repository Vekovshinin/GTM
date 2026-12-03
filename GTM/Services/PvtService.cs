using GTM.Data;
using GTM.Models;
using Microsoft.EntityFrameworkCore;

namespace GTM.Services
{
    public interface IPvtService
    {
        Task<PvtProperty?> GetAsync(int modelId, CancellationToken cancellationToken = default);
        double OilTonsToCubicMeters(double tons, PvtProperty? pvt);
        double OilCubicMetersToTons(double cubicMeters, PvtProperty? pvt);
        string StatusLabel(PvtProperty? pvt);
    }

    public sealed class PvtService : IPvtService
    {
        private readonly AppDbContext _db;

        public PvtService(AppDbContext db)
        {
            _db = db;
        }

        public Task<PvtProperty?> GetAsync(int modelId, CancellationToken cancellationToken = default) =>
            _db.PvtProperties.AsNoTracking()
                .Where(item => item.ModelId == modelId)
                .OrderByDescending(item => item.Id)
                .FirstOrDefaultAsync(cancellationToken);

        public double OilTonsToCubicMeters(double tons, PvtProperty? pvt)
        {
            var density = pvt?.OilDensity > 0 ? pvt.OilDensity : 0.85;
            return Math.Round(tons / density, 2, MidpointRounding.AwayFromZero);
        }

        public double OilCubicMetersToTons(double cubicMeters, PvtProperty? pvt)
        {
            var density = pvt?.OilDensity > 0 ? pvt.OilDensity : 0.85;
            return Math.Round(cubicMeters * density, 2, MidpointRounding.AwayFromZero);
        }

        public string StatusLabel(PvtProperty? pvt) =>
            pvt == null ? "PVT не загружен" : $"PVT: ρн={pvt.OilDensity:0.###} т/м³, Bo={pvt.Bo:0.###}";
    }
}

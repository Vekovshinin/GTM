using System.Text.Json;
using GTM.Data;
using GTM.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages
{
    public class IndexModel : PageModel
    {
        private readonly AppDbContext _db;

        public IndexModel(AppDbContext db)
        {
            _db = db;
        }

        [BindProperty(SupportsGet = true)]
        public int? Field { get; set; }

        public int ModelCount { get; private set; }
        public int JobCount { get; private set; }
        public int WellCount { get; private set; }
        public int MeasurementCount { get; private set; }
        public List<FieldOption> Fields { get; private set; } = new();
        public int SelectedWells { get; private set; }
        public int ActiveFund { get; private set; }
        public int IdleFund { get; private set; }
        public int InjectorCount { get; private set; }
        public double LastOil { get; private set; }
        public double LastGas { get; private set; }
        public double LastInjection { get; private set; }
        public double LastWaterCut { get; private set; }
        public int PlanCount { get; private set; }
        public string SchemeJson { get; private set; } = "[]";
        public string ProductionJson { get; private set; } = "{}";
        public string PlastJson { get; private set; } = "{}";

        public async Task OnGetAsync(CancellationToken cancellationToken)
        {
            try
            {
                var models = await _db.GtmModels.AsNoTracking().OrderBy(model => model.FieldName).ThenBy(model => model.Name).ToListAsync(cancellationToken);
                ModelCount = models.Count;
                JobCount = await _db.ConstructorJobs.CountAsync(cancellationToken);
                WellCount = await _db.Wells.CountAsync(well =>
                    well.WellType == "WELL" || well.WellType == "Oil" || well.WellType == "Gas", cancellationToken);
                MeasurementCount = await _db.Measurements.CountAsync(cancellationToken);

                var selectedId = Field ?? models.FirstOrDefault()?.Id;
                var selected = selectedId.HasValue ? new List<int> { selectedId.Value } : new List<int>();

                Fields = models.Select(model => new FieldOption
                {
                    Id = model.Id,
                    Title = string.IsNullOrWhiteSpace(model.FieldName) ? model.Name : $"{model.FieldName} · {model.Name}",
                    Selected = selected.Contains(model.Id)
                }).ToList();

                if (selected.Count == 0)
                    return;

                var wells = await _db.Wells.AsNoTracking().Where(well => selected.Contains(well.ModelId)).ToListAsync(cancellationToken);
                SelectedWells = wells.Count(IsProducer);
                ActiveFund = wells.Count(well => IsProducer(well) && IsWorking(well));
                IdleFund = wells.Count(well => IsProducer(well) && !IsWorking(well));
                InjectorCount = wells.Count(IsInjector);
                var injectorIds = wells.Where(IsInjector).Select(well => well.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
                PlanCount = await _db.GtmInterventions.CountAsync(item => selected.Contains(item.ModelId) && item.Status != GtmInterventionStatuses.Cancelled, cancellationToken);

                SchemeJson = JsonSerializer.Serialize(wells.Select(well => new
                {
                    id = well.Id,
                    name = well.Name,
                    type = well.WellType,
                    x = well.CoordinateX,
                    y = well.CoordinateY
                }));

                var raw = await _db.Measurements.AsNoTracking()
                    .Where(item => selected.Contains(item.ModelId))
                    .Select(item => new { item.WellId, item.Date, item.OilRate, item.LiquidRate, item.WaterRate, item.GasRate })
                    .ToListAsync(cancellationToken);
                var history = raw
                    .GroupBy(item => item.Date.Date)
                    .Select(group => new
                    {
                        Date = group.Key,
                        Oil = group.Where(item => !injectorIds.Contains(item.WellId)).Sum(item => item.OilRate),
                        Liquid = group.Where(item => !injectorIds.Contains(item.WellId)).Sum(item => item.LiquidRate),
                        Water = group.Where(item => !injectorIds.Contains(item.WellId)).Sum(item => item.WaterRate),
                        Gas = group.Where(item => !injectorIds.Contains(item.WellId)).Sum(item => item.GasRate),
                        Injection = group.Where(item => injectorIds.Contains(item.WellId)).Sum(item => item.LiquidRate)
                    })
                    .OrderBy(item => item.Date)
                    .ToList();

                var tail = history.TakeLast(90).ToList();
                var last = tail.LastOrDefault();
                if (last != null)
                {
                    LastOil = Math.Round(last.Oil, 1);
                    LastGas = Math.Round(last.Gas, 1);
                    LastInjection = Math.Round(last.Injection, 1);
                    LastWaterCut = last.Liquid <= 0 ? 0 : Math.Round(100d * last.Water / last.Liquid, 1);
                }

                ProductionJson = JsonSerializer.Serialize(new
                {
                    labels = tail.Select(item => item.Date.ToString("dd.MM")).ToArray(),
                    oil = tail.Select(item => Math.Round(item.Oil, 2)).ToArray(),
                    liquid = tail.Select(item => Math.Round(item.Liquid, 2)).ToArray(),
                    gas = tail.Select(item => Math.Round(item.Gas, 2)).ToArray(),
                    waterCut = tail.Select(item => item.Liquid <= 0 ? 0 : Math.Round(100d * item.Water / item.Liquid, 1)).ToArray()
                });

                var plasts = await _db.Plasts.AsNoTracking().Where(plast => selected.Contains(plast.ModelId)).OrderBy(plast => plast.Name).ToListAsync(cancellationToken);
                PlastJson = JsonSerializer.Serialize(new
                {
                    labels = plasts.Select(plast => plast.Name).ToArray(),
                    remaining = plasts.Select(plast => Math.Round(plast.RemainingOilReserves, 2)).ToArray(),
                    initial = plasts.Select(plast => Math.Round(plast.InitialOilReserves, 2)).ToArray(),
                    pressure = plasts.Select(plast => Math.Round(plast.CurrentPressure, 1)).ToArray()
                });
            }
            catch (Exception)
            {
                Fields = new();
            }
        }

        public sealed class FieldOption
        {
            public int Id { get; init; }
            public string Title { get; init; } = string.Empty;
            public bool Selected { get; init; }
        }

        private static bool IsProducer(Well well) => !IsInjector(well) && !IsHub(well);

        private static bool IsHub(Well well)
        {
            var type = (well.WellType ?? string.Empty).ToUpperInvariant();
            return type is "UKPG" or "GTM" or "GCP" or "DKS" or "GPZ" or "SRG";
        }

        private static bool IsWorking(Well well)
        {
            if (well.FundStatus is WellFundStatuses.Stopped or WellFundStatuses.Repair)
                return false;
            var status = well.Status ?? string.Empty;
            return !status.Equals("Stopped", StringComparison.OrdinalIgnoreCase)
                   && !status.Equals("Inactive", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsInjector(Well well)
        {
            var type = well.WellType ?? string.Empty;
            return type.Contains("INJ", StringComparison.OrdinalIgnoreCase)
                   || type.Contains("Injection", StringComparison.OrdinalIgnoreCase)
                   || type.Contains("НАГН", StringComparison.OrdinalIgnoreCase);
        }
    }
}

using GTM.Data;
using GTM.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages.Plans
{
    public class IndexModel : PageModel
    {
        private readonly AppDbContext _db;

        public IndexModel(AppDbContext db)
        {
            _db = db;
        }

        public List<Card> Items { get; private set; } = new();

        public async Task OnGetAsync(CancellationToken cancellationToken)
        {
            var programs = await _db.InterventionPrograms.AsNoTracking()
                .Include(item => item.Model)
                .Include(item => item.Items)
                .OrderByDescending(item => item.CreatedAt)
                .ToListAsync(cancellationToken);

            Items = programs.Select(item => new Card
            {
                Id = item.Id,
                Name = item.Name,
                Field = item.Model?.FieldName ?? item.Model?.Name ?? "Месторождение",
                ModelName = item.Model?.Name ?? "",
                Count = item.Items.Count,
                Status = item.Status,
                Created = item.CreatedAt
            }).ToList();
        }

        public sealed class Card
        {
            public int Id { get; init; }
            public string Name { get; init; } = string.Empty;
            public string Field { get; init; } = string.Empty;
            public string ModelName { get; init; } = string.Empty;
            public int Count { get; init; }
            public string Status { get; init; } = string.Empty;
            public DateTime Created { get; init; }
        }
    }
}

using GTM.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GTM.Pages.Models
{
    public class CreateModel : PageModel
    {
        private readonly ModelImportService _import;

        public CreateModel(ModelImportService import)
        {
            _import = import;
        }

        [BindProperty]
        public string Name { get; set; } = string.Empty;

        [BindProperty]
        public string? FieldName { get; set; }

        [BindProperty]
        public string? GroupName { get; set; }

        [BindProperty]
        public DateTime? AsOfDate { get; set; }

        [BindProperty]
        public string? Comment { get; set; }

        [BindProperty]
        public IFormFile? ZipFile { get; set; }

        public string? Message { get; set; }

        public void OnGet()
        {
            AsOfDate ??= DateTime.UtcNow.Date;
        }

        public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
        {
            var result = await _import.ImportAsync(
                ZipFile!,
                Name,
                FieldName,
                GroupName,
                AsOfDate,
                Comment,
                cancellationToken);

            if (!result.Success)
            {
                Message = result.Message;
                return Page();
            }

            return Redirect($"/models/{result.ModelId}");
        }
    }
}

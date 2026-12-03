using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GTM.Pages.Constructor
{
    public class GtmRedirectModel : PageModel
    {
        public IActionResult OnGet(int id, int? effectId)
        {
            var url = $"/constructor/{id}/plans";
            if (effectId.HasValue)
                url += $"?effectId={effectId}";
            return Redirect(url);
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GTM.Pages.Upload
{
    public class IndexModel : PageModel
    {
        public IActionResult OnGet() => Redirect("/models/create");
    }
}

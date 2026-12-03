using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using GTM.Data;
using GTM.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GTM.Pages.Account
{
    [AllowAnonymous]
    public class LoginModel : PageModel
    {
        private readonly AppDbContext _db;

        public LoginModel(AppDbContext db)
        {
            _db = db;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? Error { get; private set; }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return Page();

            var user = await _db.AppUsers.AsNoTracking()
                .FirstOrDefaultAsync(item => item.Login == Input.Login && item.IsActive, cancellationToken);

            if (user == null || !PasswordHasher.Verify(Input.Password, user.PasswordHash))
            {
                Error = "Неверный логин или пароль.";
                return Page();
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, user.Login),
                new(ClaimTypes.Role, user.Role),
                new("display", user.DisplayName)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToPage("/Index");
        }

        public sealed class InputModel
        {
            [Required, Display(Name = "Логин")]
            public string Login { get; set; } = "admin";

            [Required, DataType(DataType.Password), Display(Name = "Пароль")]
            public string Password { get; set; } = "admin";
        }
    }
}

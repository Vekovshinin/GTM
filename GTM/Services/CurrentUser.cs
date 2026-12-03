using System.Security.Claims;

namespace GTM.Services
{
    public interface ICurrentUser
    {
        bool IsAuthenticated { get; }
        string Login { get; }
        string DisplayName { get; }
        string Role { get; }
        bool IsInRole(params string[] roles);
    }

    public sealed class CurrentUser : ICurrentUser
    {
        private readonly IHttpContextAccessor _http;

        public CurrentUser(IHttpContextAccessor http)
        {
            _http = http;
        }

        private ClaimsPrincipal? Principal => _http.HttpContext?.User;

        public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

        public string Login => Principal?.Identity?.Name ?? "guest";

        public string DisplayName =>
            Principal?.FindFirstValue("display") ?? Principal?.Identity?.Name ?? "Гость";

        public string Role =>
            Principal?.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        public bool IsInRole(params string[] roles) =>
            roles.Any(role => Principal?.IsInRole(role) == true);
    }
}
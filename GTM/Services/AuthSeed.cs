using System.Security.Cryptography;
using System.Text;
using GTM.Data;
using GTM.Models;
using Microsoft.EntityFrameworkCore;

namespace GTM.Services
{
    public static class PasswordHasher
    {
        public static string Hash(string password)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes("gtm:" + password));
            return Convert.ToHexString(bytes);
        }

        public static bool Verify(string password, string hash) =>
            string.Equals(Hash(password), hash, StringComparison.OrdinalIgnoreCase);
    }

    public static class AuthSeed
    {
        public static async Task EnsureAsync(AppDbContext db, CancellationToken cancellationToken = default)
        {
            if (await db.AppUsers.AnyAsync(cancellationToken))
                return;

            db.AppUsers.AddRange(
                new AppUser { Login = "admin", DisplayName = "Администратор", Role = AppRoles.Admin, PasswordHash = PasswordHasher.Hash("admin") },
                new AppUser { Login = "engineer", DisplayName = "Инженер", Role = AppRoles.Engineer, PasswordHash = PasswordHasher.Hash("engineer") },
                new AppUser { Login = "geologist", DisplayName = "Геолог", Role = AppRoles.Geologist, PasswordHash = PasswordHasher.Hash("geologist") },
                new AppUser { Login = "manager", DisplayName = "Руководитель", Role = AppRoles.Manager, PasswordHash = PasswordHasher.Hash("manager") });

            await db.SaveChangesAsync(cancellationToken);
        }
    }
}

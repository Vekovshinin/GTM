using System.ComponentModel.DataAnnotations;

namespace GTM.Models
{
    public static class AppRoles
    {
        public const string Admin = "Admin";
        public const string Engineer = "Engineer";
        public const string Geologist = "Geologist";
        public const string Manager = "Manager";

        public static readonly string[] All = { Admin, Engineer, Geologist, Manager };
    }

    public class AppUser
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(64)]
        public string Login { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required, MaxLength(128)]
        public string DisplayName { get; set; } = string.Empty;

        [Required, MaxLength(32)]
        public string Role { get; set; } = AppRoles.Engineer;

        public bool IsActive { get; set; } = true;
    }
}

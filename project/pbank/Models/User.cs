using System.ComponentModel.DataAnnotations;

namespace PBank.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Role { get; set; } = "User";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string? EmailCode { get; set; }

        public DateTime? EmailCodeExpiresAt { get; set; }

        public bool IsEmailConfirmed { get; set; } = false;
    }
}
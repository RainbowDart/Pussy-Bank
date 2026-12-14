using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PBank.Models
{
    public class Account
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        public string AccountNumber { get; set; } = string.Empty;

        public decimal Balance { get; set; } = 0;

        public string Currency { get; set; } = "RUB";

        public string Type { get; set; } = "Debit";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
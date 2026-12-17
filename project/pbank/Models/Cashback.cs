using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PBank.Models
{
    public class Cashback
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        [Required]
        public int CategoryId { get; set; }

        [ForeignKey("CategoryId")]
        public CashbackCategory? Category { get; set; }

        public decimal Balance { get; set; } = 0;

        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

        public string? WeekKey { get; set; }
    }
}
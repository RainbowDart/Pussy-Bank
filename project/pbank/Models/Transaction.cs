using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PBank.Models
{
    public class Transaction
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int FromAccountId { get; set; }

        [ForeignKey("FromAccountId")]
        public Account? FromAccount { get; set; }

        [Required]
        public int ToAccountId { get; set; }

        [ForeignKey("ToAccountId")]
        public Account? ToAccount { get; set; }

        [Required]
        public decimal Amount { get; set; }

        public DateTime Date { get; set; } = DateTime.UtcNow;

        public string Type { get; set; } = "Transfer";

        public string? Message { get; set; }
    }
}
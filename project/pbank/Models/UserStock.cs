using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PBank.Models
{
    public class UserStock
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        [Required]
        public int StockId { get; set; }

        [ForeignKey("StockId")]
        public Stock? Stock { get; set; }

        [Required]
        public int Quantity { get; set; }

        public decimal AveragePrice { get; set; } 

        public DateTime PurchasedAt { get; set; } = DateTime.UtcNow;
    }
}
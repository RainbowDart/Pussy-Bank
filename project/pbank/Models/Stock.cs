using System.ComponentModel.DataAnnotations;

namespace PBank.Models
{
    public class Stock
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Ticker { get; set; } = string.Empty; 

        [Required]
        public string CompanyName { get; set; } = string.Empty;

        [Required]
        public decimal Price { get; set; } 

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
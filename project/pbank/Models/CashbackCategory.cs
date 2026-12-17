using System.ComponentModel.DataAnnotations;

namespace PBank.Models
{
    public class CashbackCategory
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public decimal Percent { get; set; }

        public string? WeekKey { get; set; }
    }
}
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PBank.Models
{
    public class Card
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int AccountId { get; set; }

        [ForeignKey("AccountId")]
        public Account? Account { get; set; }

        public string CardNumber { get; set; } = string.Empty;

        public string CardHolder { get; set; } = string.Empty;

        public string ExpiryDate { get; set; } = string.Empty;

        public string CVV { get; set; } = string.Empty;

        public string Status { get; set; } = "Active";

        public string Design { get; set; } = "classic";
    }
}
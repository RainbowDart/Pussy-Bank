using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PBank.Models
{
    public class BrokerAccount
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        public decimal Balance { get; set; } = 0; 

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PBank.Models
{
    public class Credit
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        [Required]
        public decimal Amount { get; set; }

        [Required]
        public decimal InterestRate { get; set; }

        [Required]
        public int TermMonths { get; set; }

        public decimal MonthlyPayment { get; set; }

        public decimal RemainingDebt { get; set; }

        public string Status { get; set; } = "Pending";

        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;

        public decimal RequestedAmount { get; set; }
        public decimal RequestedRate { get; set; }
        public int RequestedTermMonths { get; set; }

        public decimal ApprovedAmount { get; set; }
        public decimal ApprovedRate { get; set; }
        public int ApprovedTermMonths { get; set; }

        public int? ApprovedByUserId { get; set; }
        public DateTime? ApprovedAt { get; set; }

        public string? RejectReason { get; set; }
    }
}
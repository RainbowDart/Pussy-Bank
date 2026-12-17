using System;
using System.Runtime.Serialization;

namespace Desktop.Models
{
    [DataContract]
    public class Credit
    {
        [DataMember(Name = "id")]
        public int Id { get; set; }

        [DataMember(Name = "userId")]
        public int UserId { get; set; }

        [DataMember(Name = "amount")]
        public decimal Amount { get; set; }

        [DataMember(Name = "interestRate")]
        public decimal InterestRate { get; set; }

        [DataMember(Name = "termMonths")]
        public int TermMonths { get; set; }

        [DataMember(Name = "monthlyPayment")]
        public decimal MonthlyPayment { get; set; }

        [DataMember(Name = "remainingDebt")]
        public decimal RemainingDebt { get; set; }

        [DataMember(Name = "status")]
        public string Status { get; set; } = "Active";

        [DataMember(Name = "issuedAt")]
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    }
}

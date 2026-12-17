using System;
using System.Runtime.Serialization;

namespace Desktop.Models
{
    [DataContract]
    public class Account
    {
        [DataMember(Name = "id")]
        public int Id { get; set; }

        [DataMember(Name = "userId")]
        public int UserId { get; set; }

        [DataMember(Name = "accountNumber")]
        public string AccountNumber { get; set; } = string.Empty;

        [DataMember(Name = "balance")]
        public decimal Balance { get; set; }

        [DataMember(Name = "currency")]
        public string Currency { get; set; } = "RUB";

        [DataMember(Name = "type")]
        public string Type { get; set; } = "Debit";

        [DataMember(Name = "createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DataMember(Name = "user")]
        public User User { get; set; }
    }
}

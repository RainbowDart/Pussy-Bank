using System;
using System.Runtime.Serialization;

namespace Desktop.Models
{
    [DataContract]
    public class Transaction
    {
        [DataMember(Name = "id")]
        public int Id { get; set; }

        [DataMember(Name = "fromAccountId")]
        public int FromAccountId { get; set; }

        [DataMember(Name = "fromAccount")]
        public Account FromAccount { get; set; }

        [DataMember(Name = "toAccountId")]
        public int ToAccountId { get; set; }

        [DataMember(Name = "toAccount")]
        public Account ToAccount { get; set; }

        [DataMember(Name = "amount")]
        public decimal Amount { get; set; }

        [DataMember(Name = "date")]
        public DateTime Date { get; set; } = DateTime.UtcNow;

        [DataMember(Name = "type")]
        public string Type { get; set; } = "Transfer";
    }
}

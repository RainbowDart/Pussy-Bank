using System.Runtime.Serialization;

namespace Desktop.Models
{
    [DataContract]
    public class Card
    {
        [DataMember(Name = "id")]
        public int Id { get; set; }

        [DataMember(Name = "accountId")]
        public int AccountId { get; set; }

        [DataMember(Name = "account")]
        public Account Account { get; set; }

        [DataMember(Name = "cardNumber")]
        public string CardNumber { get; set; } = string.Empty;

        [DataMember(Name = "cardHolder")]
        public string CardHolder { get; set; } = string.Empty;

        [DataMember(Name = "expiryDate")]
        public string ExpiryDate { get; set; } = string.Empty;

        [DataMember(Name = "cvv")]
        public string CVV { get; set; } = string.Empty;

        [DataMember(Name = "status")]
        public string Status { get; set; } = "Active";
    }
}

using System;
using System.Runtime.Serialization;

namespace Desktop.Models
{
    [DataContract]
    public class Stock
    {
        [DataMember(Name = "id")]
        public int Id { get; set; }

        [DataMember(Name = "ticker")]
        public string Ticker { get; set; } = string.Empty;

        [DataMember(Name = "companyName")]
        public string CompanyName { get; set; } = string.Empty;

        [DataMember(Name = "price")]
        public decimal Price { get; set; }

        [DataMember(Name = "updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}

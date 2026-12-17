using System.Runtime.Serialization;

namespace Desktop.Models
{
    [DataContract]
    public class CashbackCategory
    {
        [DataMember(Name = "id")]
        public int Id { get; set; }

        [DataMember(Name = "name")]
        public string Name { get; set; } = string.Empty;

        [DataMember(Name = "percent")]
        public decimal Percent { get; set; }
    }
}

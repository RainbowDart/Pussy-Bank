using System;
using System.Runtime.Serialization;

namespace Desktop.Models
{
    [DataContract]
    public class SupportTicket
    {
        [DataMember(Name = "id")]
        public int Id { get; set; }

        [DataMember(Name = "userId")]
        public int UserId { get; set; }

        [DataMember(Name = "subject")]
        public string Subject { get; set; } = string.Empty;

        [DataMember(Name = "message")]
        public string Message { get; set; } = string.Empty;

        [DataMember(Name = "status")]
        public string Status { get; set; } = "Open";

        [DataMember(Name = "createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

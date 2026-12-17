using System;
using System.Runtime.Serialization;

namespace Desktop.Models
{
    [DataContract]
    public class User
    {
        [DataMember(Name = "id")]
        public int Id { get; set; }

        [DataMember(Name = "email")]
        public string Email { get; set; } = string.Empty;

        [DataMember(Name = "passwordHash")]
        public string PasswordHash { get; set; } = string.Empty;

        [DataMember(Name = "fullName")]
        public string FullName { get; set; } = string.Empty;

        [DataMember(Name = "role")]
        public string Role { get; set; } = "User";

        [DataMember(Name = "createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

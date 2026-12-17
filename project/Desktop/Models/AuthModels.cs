using System.Runtime.Serialization;

namespace Desktop.Models
{
    [DataContract]
    public class RegisterDto
    {
        [DataMember(Name = "email")]
        public string Email { get; set; } = string.Empty;

        [DataMember(Name = "password")]
        public string Password { get; set; } = string.Empty;

        [DataMember(Name = "fullName")]
        public string FullName { get; set; } = string.Empty;
    }

    [DataContract]
    public class LoginDto
    {
        [DataMember(Name = "email")]
        public string Email { get; set; } = string.Empty;

        [DataMember(Name = "password")]
        public string Password { get; set; } = string.Empty;
    }

    [DataContract]
    public class AuthResponse
    {
        [DataMember(Name = "token")]
        public string Token { get; set; } = string.Empty;

        [DataMember(Name = "role")]
        public string Role { get; set; } = string.Empty;
    }
}

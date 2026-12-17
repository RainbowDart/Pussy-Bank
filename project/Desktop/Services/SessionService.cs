using System;
using System.Collections.Generic;
using System.Text;
using System.Web.Script.Serialization;
using Desktop.Models;

namespace Desktop.Services
{
    public sealed class SessionChangedEventArgs : EventArgs
    {
        public SessionChangedEventArgs(bool isAuthenticated, string message, bool isError)
        {
            IsAuthenticated = isAuthenticated;
            Message = message;
            IsError = isError;
        }

        public bool IsAuthenticated { get; private set; }

        public string Message { get; private set; }

        public bool IsError { get; private set; }
    }

    /// <summary>
    /// Keeps the current JWT and the identity decoded from it.
    /// The session lives only for the lifetime of the application process.
    /// </summary>
    public static class SessionService
    {
        private const string NameIdentifierClaim = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier";
        private const string NameClaim = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name";
        private const string RoleClaim = "http://schemas.microsoft.com/ws/2008/06/identity/claims/role";
        private const string EmailClaim = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress";

        public static string Token { get; private set; }

        public static User CurrentUser { get; private set; }

        public static string Role { get; private set; }

        public static int UserId
        {
            get { return CurrentUser != null ? CurrentUser.Id : 0; }
        }

        public static bool IsAuthenticated
        {
            get { return !string.IsNullOrWhiteSpace(Token); }
        }

        public static bool IsAdmin
        {
            get { return string.Equals(Role, "Admin", StringComparison.OrdinalIgnoreCase); }
        }

        public static bool IsEmployee
        {
            get { return string.Equals(Role, "Employee", StringComparison.OrdinalIgnoreCase); }
        }

        /// <summary>Only Admin may delete records.</summary>
        public static bool CanDelete
        {
            get { return IsAdmin; }
        }

        /// <summary>Admin and Employee see records of every user.</summary>
        public static bool CanViewAll
        {
            get { return IsAdmin || IsEmployee; }
        }

        public static event EventHandler<SessionChangedEventArgs> SessionChanged;

        public static void SignIn(AuthResponse response, string email)
        {
            if (response == null || string.IsNullOrWhiteSpace(response.Token))
                throw new ArgumentException("Сервер не вернул токен авторизации.", "response");

            Token = response.Token;
            Role = string.IsNullOrWhiteSpace(response.Role) ? "User" : response.Role;

            Dictionary<string, object> claims = ReadClaims(response.Token);

            int id = 0;
            string claimId = GetClaim(claims, NameIdentifierClaim, "nameid", "sub");
            if (!string.IsNullOrWhiteSpace(claimId))
                int.TryParse(claimId, out id);

            string claimRole = GetClaim(claims, RoleClaim, "role");
            if (string.IsNullOrWhiteSpace(Role) && !string.IsNullOrWhiteSpace(claimRole))
                Role = claimRole;

            string fullName = GetClaim(claims, NameClaim, "unique_name", "name");
            string claimEmail = GetClaim(claims, EmailClaim, "email");

            if (string.IsNullOrWhiteSpace(fullName))
                fullName = email ?? string.Empty;

            if (string.IsNullOrWhiteSpace(claimEmail))
                claimEmail = email ?? string.Empty;

            CurrentUser = new User
            {
                Id = id,
                Email = claimEmail,
                FullName = fullName,
                Role = Role,
                PasswordHash = string.Empty
            };

            RaiseSessionChanged(true, null, false);
        }

        public static void SignOut(string message = null, bool isError = false)
        {
            if (!IsAuthenticated)
                return;

            Reset();
            RaiseSessionChanged(false, message, isError);
        }

        private static void Reset()
        {
            Token = null;
            CurrentUser = null;
            Role = null;
        }

        private static void RaiseSessionChanged(bool isAuthenticated, string message, bool isError)
        {
            EventHandler<SessionChangedEventArgs> handler = SessionChanged;
            if (handler != null)
                handler(null, new SessionChangedEventArgs(isAuthenticated, message, isError));
        }

        private static Dictionary<string, object> ReadClaims(string token)
        {
            try
            {
                string[] parts = token.Split('.');
                if (parts.Length < 2)
                    return new Dictionary<string, object>();

                string payload = parts[1].Replace('-', '+').Replace('_', '/');
                int remainder = payload.Length % 4;
                if (remainder > 0)
                    payload = payload.PadRight(payload.Length + (4 - remainder), '=');

                byte[] bytes = Convert.FromBase64String(payload);
                string json = Encoding.UTF8.GetString(bytes);

                JavaScriptSerializer serializer = new JavaScriptSerializer();
                return serializer.DeserializeObject(json) as Dictionary<string, object>
                       ?? new Dictionary<string, object>();
            }
            catch
            {
                // A damaged token must not crash the sign-in flow. Identity falls back to the login form.
                return new Dictionary<string, object>();
            }
        }

        private static string GetClaim(Dictionary<string, object> claims, params string[] keys)
        {
            if (claims == null)
                return null;

            foreach (string key in keys)
            {
                object value;
                if (!claims.TryGetValue(key, out value) || value == null)
                    continue;

                string text = value as string;
                if (text != null)
                    return text;

                object[] array = value as object[];
                if (array != null && array.Length > 0)
                    return array[0] as string;

                return value.ToString();
            }

            return null;
        }
    }
}

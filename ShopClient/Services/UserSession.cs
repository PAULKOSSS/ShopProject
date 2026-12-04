using System;
using System.Text;
using System.Text.Json;

namespace ShopClient.Services
{
    public static class UserSession
    {
        public static string? Token { get; private set; }
        public static string Login { get; private set; } = "Гость";
        public static string Role { get; private set; } = "Guest"; // Guest, Customer, Manager, Admin
        public static int UserId { get; private set; } = 0;

        public static bool IsAuthorized => !string.IsNullOrEmpty(Token);
        public static bool IsAdmin => Role == "Admin";
        public static bool IsManagerOrAdmin => Role == "Admin" || Role == "Manager";

        public static void SetSession(string token, string login, string role)
        {
            Token = token;
            Login = login;
            Role = role;
            UserId = ExtractUserIdFromJwt(token);
        }

        public static void Clear()
        {
            Token = null;
            Login = "Гость";
            Role = "Guest";
            UserId = 0;
        }

        private static int ExtractUserIdFromJwt(string jwt)
        {
            try
            {
                var parts = jwt.Split('.');
                if (parts.Length < 2) return 0;

                string payload = parts[1].Replace('-', '+').Replace('_', '/');
                switch (payload.Length % 4)
                {
                    case 2: payload += "=="; break;
                    case 3: payload += "="; break;
                }

                byte[] bytes = Convert.FromBase64String(payload);
                string json = Encoding.UTF8.GetString(bytes);

                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("sub", out var subProp))
                {
                    return int.Parse(subProp.GetString() ?? "0");
                }
            }
            catch
            {
            }
            return 0;
        }
    }
}
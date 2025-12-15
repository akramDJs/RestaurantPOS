using System;
using System.Security.Cryptography;
using System.Text;

namespace Restaurant.Data.Utils
{
    public static class PasswordHelper
    {
        // Main method to hash a password
        public static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        // Verify if a plain password matches a hashed one
        public static bool Verify(string password, string hashedPassword)
        {
            return HashPassword(password) == hashedPassword;
        }

        // ✅ Alias for backward compatibility
        public static string Hash(string password)
        {
            return HashPassword(password);
        }
    }
}

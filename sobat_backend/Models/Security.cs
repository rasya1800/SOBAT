using System.Security.Cryptography;
using System.Text;

namespace sobat_backend.Models
{
    public static class Security
    {
        public static string HashPin(string pin)
        {
            using var rng = RandomNumberGenerator.Create();
            var salt = new byte[16]; rng.GetBytes(salt);
            var pbkdf2 = new Rfc2898DeriveBytes(pin, salt, 100_000, HashAlgorithmName.SHA256);
            var hash = pbkdf2.GetBytes(32);
            return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }

        public static bool VerifyPin(string pin, string stored)
        {
            var parts = stored.Split('.');
            if (parts.Length != 2) return false;
            var salt = Convert.FromBase64String(parts[0]);
            var expected = Convert.FromBase64String(parts[1]);
            var pbkdf2 = new Rfc2898DeriveBytes(pin, salt, 100_000, HashAlgorithmName.SHA256);
            var calc = pbkdf2.GetBytes(32);
            return CryptographicOperations.FixedTimeEquals(expected, calc);
        }

        public static string GenerateOtp(int length = 6)
        {
            const string digits = "0123456789";
            var data = new byte[length];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(data);
            var sb = new StringBuilder(length);
            foreach (var b in data) sb.Append(digits[b % digits.Length]);
            return sb.ToString();
        }
    }
}

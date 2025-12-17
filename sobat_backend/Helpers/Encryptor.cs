using System.Security.Cryptography;
using System.Text;

namespace sobat_backend.Helpers
{
    public static class Encryptor
    {
        // SIMPAN di appsettings kalau mau (lalu baca via IConfiguration)
        private const string Passphrase = "SobatAquaproof_Passphrase_2025";
        private const string SaltString = "SobatAquaproof_Salt!!";

        private static (byte[] Key, byte[] Salt) Derive()
        {
            var salt = Encoding.UTF8.GetBytes(SaltString);
            using var kdf = new Rfc2898DeriveBytes(Passphrase, salt, 100_000, HashAlgorithmName.SHA256);
            var key = kdf.GetBytes(32);   // AES-256
            return (key, salt);
        }

        public static string Encrypt(string plainText)
        {
            var (key, _) = Derive();
            using var aes = Aes.Create();
            aes.Key = key;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            // IV random per pesan
            aes.GenerateIV();
            var iv = aes.IV;

            using var enc = aes.CreateEncryptor(aes.Key, iv);
            var pt = Encoding.UTF8.GetBytes(plainText);
            var ct = enc.TransformFinalBlock(pt, 0, pt.Length);

            // simpan: IV || CT (keduanya base64, dipisah ':')
            var ivB64 = Convert.ToBase64String(iv);
            var ctB64 = Convert.ToBase64String(ct);
            return $"{ivB64}:{ctB64}";
        }

        public static string Decrypt(string cipherPacked)
        {
            var parts = cipherPacked.Split(':');
            if (parts.Length != 2) throw new CryptographicException("Cipher format invalid.");
            var iv = Convert.FromBase64String(parts[0]);
            var ct = Convert.FromBase64String(parts[1]);

            var (key, _) = Derive();
            using var aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using var dec = aes.CreateDecryptor(aes.Key, aes.IV);
            var pt = dec.TransformFinalBlock(ct, 0, ct.Length);
            return Encoding.UTF8.GetString(pt);
        }

        public static string? DecryptSafe(string? cipherPacked)
        {
            if (string.IsNullOrWhiteSpace(cipherPacked))
                return null;

            try
            {
                return Decrypt(cipherPacked);
            }
            catch
            {
                return null; // kalau gagal (mis. key beda, format rusak, null)
            }
        }

        /// <summary>
        /// Utility: Cek apakah teks terenkripsi valid (bisa didekripsi tanpa error)
        /// </summary>
        public static bool IsValidCipher(string? cipherPacked)
        {
            return DecryptSafe(cipherPacked) != null;
        }


        // bonus: OTP numeric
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

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace sobat_backend.Helpers
{
    public static class TokenHelper
    {
        // ===== Refresh token (plain untuk client) =====
        public static string GenerateRefreshTokenPlain(int size = 32)
        {
            var bytes = new byte[size];
            RandomNumberGenerator.Fill(bytes);
            return Convert.ToBase64String(bytes);
        }

        // Hash deterministik berbasis SHA256 (tanpa salt) -> mudah lookup via index TOKENHASH
        // Karena refresh token random 256-bit, salt tidak krusial. Kolom TOKENSALT tetap diisi "-" saja.
        public static string ComputeTokenHash(string token)
        {
            using var sha = SHA256.Create();
            var raw = sha.ComputeHash(Encoding.UTF8.GetBytes(token));
            return Convert.ToBase64String(raw); // 44 chars base64
        }

        // ===== Access token (JWT) =====
        public static string GenerateJwt(
            IConfiguration cfg,
            int idCust,
            string? msisdn,
            out DateTime expiresAtUtc)
        {
            var section = cfg.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(section["Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var now = DateTime.UtcNow;
            var minutes = int.Parse(section["AccessTokenMinutes"] ?? "30");
            expiresAtUtc = now.AddMinutes(minutes);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, (msisdn ?? idCust.ToString())),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim("sid", idCust.ToString())
            };
            if (!string.IsNullOrWhiteSpace(msisdn))
                claims.Add(new Claim("phone", msisdn!));

            var token = new JwtSecurityToken(
                issuer: section["Issuer"],
                audience: section["Audience"],
                claims: claims,
                notBefore: now,
                expires: expiresAtUtc,
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public static string GenerateJwtForAppUser(
        IConfiguration cfg,
        int appUserId,
        string winLoginName,
        out DateTime expiresAtUtc)
            {
                var section = cfg.GetSection("Jwt");
                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(section["Key"]!));
                var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

                var now = DateTime.UtcNow;
                var minutes = int.Parse(section["AccessTokenMinutes"] ?? "30");
                expiresAtUtc = now.AddMinutes(minutes);

                var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, winLoginName),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim("aid", appUserId.ToString()),   // AppUser ID
            new Claim("win", winLoginName)            // WinLoginName
        };

                var token = new JwtSecurityToken(
                    issuer: section["Issuer"],
                    audience: section["Audience"],
                    claims: claims,
                    notBefore: now,
                    expires: expiresAtUtc,
                    signingCredentials: creds);

                return new JwtSecurityTokenHandler().WriteToken(token);
            }

    }
}

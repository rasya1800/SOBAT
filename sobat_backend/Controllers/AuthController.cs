using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Dtos;
using sobat_backend.Helpers; // Encryptor
using sobat_backend.Models; // untuk M_SOB_CUST & M_SOB_CUST_OTP
using sobat_backend.Services;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using static System.Net.WebRequestMethods;


namespace sobat_backend.Controllers
{

    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IHttpClientFactory _http;
        private readonly IConfiguration _cfg;
        private readonly WaService _waService; // ✅ tambahkan
        public AuthController(AppDbContext db, IHttpClientFactory http, IConfiguration cfg, WaService waService)
        {
            _db = db;
            _http = http;
            _cfg = cfg;
            _waService = waService; // ✅ simpan service
        }

        // ======== NESTED DTOs & SECURITY (biar tidak masalah namespace) ========
        public record RegisterRequest(
            string NoHp,
            string Pin,
            string Nama,
            string? Email = null,
            string? Profesi = null,
            string? JenisKelamin = null,
            string? TempatLahir = null,
            DateTime? TanggalLahir = null,
            string? Alamat = null,
            string? Provinsi = null,
            string? Kota = null,
            string? Kecamatan = null,
            string? Kelurahan = null,
            string? KodePos = null
        );

        public record VerifyOtpRequest(string NoHp, string Otp);
        public record LoginRequest(string NoHp, string Pin);
        public record LoginResponse(bool Success, string Message, int? CustomerId = null);
        public record SendOtpRequest(string NoHp);
        public record VerifyOnlyRequest(string NoHp, string Otp);
        public record ForgotPinRequest(string NoHp);
        public record ForgotPinVerify(string NoHp,string Otp);
        public record ForgotPinReset(string NoHp, string Otp, string NewPin);
        public record RefreshRequest(string RefreshToken);
        public record LogoutRequest(string RefreshToken);

        // Tambahkan DTO untuk request delete
        public record AuthDeleteRequest(int IdCust, int? DeletedBy = null, string? Reason = null);


        private static string DigitsOnly(string s) =>
        string.IsNullOrWhiteSpace(s) ? "" : new string(s.Where(char.IsDigit).ToArray());


        static class Security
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


        // ======================================================================
        private static string NormalizeMsisdn(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            // ambil hanya digit
            var digits = new string(input.Where(char.IsDigit).ToArray());
            if (digits.Length == 0) return string.Empty;

            // sudah 62xxxx
            if (digits.StartsWith("62")) return digits;

            // 0xxxxxxxx -> 62 + (tanpa 0)
            if (digits.StartsWith("0")) return "62" + digits[1..];

            // kasus seperti 813xxxx (tanpa 0/62) -> tambahkan 62
            return "62" + digits;
        }



        //   private async Task<(bool ok, string respText)> SendWaOtpAsync(
        //string rawHp, string otp, CancellationToken ct = default)
        //   {
        //       var hp = NormalizeMsisdn(rawHp);
        //       var baseUrl = "https://acum.unichemindo.com/wa_api/api/SendWAExBody";

        //       // pesan sesuai spesifikasi
        //       var pesan = $"SB-{otp}";

        //       // to_name sesuai permintaan: "SB-req.NoHp"
        //       // (kalau mau rapi ke digit-only: $"SB-{DigitsOnly(rawHp)}")
        //       var toName = $"SB-{rawHp}";

        //       var qs = new Dictionary<string, string>
        //       {
        //           ["to_number"] = hp,
        //           ["to_name"] = toName,
        //           ["template"] = "OTP",
        //           ["pesan"] = pesan,
        //       };

        //       var query = string.Join("&", qs.Select(kv =>
        //           $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}"));

        //       var url = $"{baseUrl}?{query}";

        //       var client = _http.CreateClient();
        //       client.Timeout = TimeSpan.FromSeconds(10);

        //       using var res = await client.GetAsync(url, ct);
        //       var text = await res.Content.ReadAsStringAsync(ct);
        //       return (res.IsSuccessStatusCode, text);
        //   }

        //    private async Task<(bool ok, string respText)> SendWaOtpAsync(
        //string rawHp, string otp, CancellationToken ct = default)
        //    {
        //        var hp = NormalizeMsisdn(rawHp);
        //        var baseUrl = "https://acum.unichemindo.com/wa_api/api/SendWA";

        //        // body request sesuai spesifikasi API
        //        var payload = new
        //        {
        //            to_number = hp,
        //            to_name = $"SB-{rawHp}",   // atau cukup rawHp, tergantung kebutuhan
        //            template = "OTP",
        //            body = new[]
        //            {
        //        new {
        //            key = otp,
        //            value = "a_1",
        //            value_text = $"SB-{otp}"
        //        }
        //    }
        //        };

        //        var client = _http.CreateClient();
        //        client.Timeout = TimeSpan.FromSeconds(10);

        //        var json = System.Text.Json.JsonSerializer.Serialize(payload);
        //        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        //        using var res = await client.PostAsync(baseUrl, content, ct);
        //        var text = await res.Content.ReadAsStringAsync(ct);

        //        return (res.IsSuccessStatusCode, text);
        //    }


        //[HttpPost("auth_register")]
        //public async Task<IActionResult> Register([FromBody] RegisterRequest req)
        //{
        //    using var tx = await _db.Database.BeginTransactionAsync();
        //    try
        //    {
        //        // 1) Get ID_CUST_OTP M_SOB_CUST_OTP (tanpa OTP)
        //        var otpRow = await _db.M_SOB_CUST_OTP.FirstOrDefaultAsync(x => x.NO_HP == req.NoHp);
        //        if (otpRow == null)
        //        {
        //            // belum ada -> buat baru
        //            otpRow = new M_SOB_CUST_OTP
        //            {
        //                NO_HP = req.NoHp,
        //                PIN = req.Pin,                 // set PIN di OTP table
        //                OTP = null,                    // register tanpa OTP
        //                REGISTER_DATETIME = DateTime.UtcNow,
        //                ATTEMPT = 0,
        //                ISBLOCKED = false
        //            };
        //            _db.M_SOB_CUST_OTP.Add(otpRow);
        //            await _db.SaveChangesAsync();      // penting: butuh ID_CUST_OTP untuk step berikutnya
        //        }
        //        else
        //        {
        //            // sudah ada -> update PIN & meta
        //            otpRow.PIN = req.Pin;              // update PIN di OTP table
        //            otpRow.ATTEMPT = 0;
        //            otpRow.ISBLOCKED = false;
        //            otpRow.OTP = null;                 // pastikan null (tanpa OTP)
        //            otpRow.REGISTER_DATETIME = DateTime.UtcNow;
        //            await _db.SaveChangesAsync();
        //        }

        //        // 2) Upsert M_SOB_CUST
        //        var cust = await _db.M_SOB_CUST.FirstOrDefaultAsync(c => c.ID_CUST_OTP == otpRow.ID_CUST_OTP);
        //        if (cust != null)
        //        {
        //            if (cust.ISACTIVE == true) // sudah aktif → tidak usah apa-apa
        //            {
        //                await tx.CommitAsync();
        //                return Ok(new { success = true, message = "Akun sudah aktif, silakan login." });
        //            }

        //            // belum aktif → update data profil & aktifkan
        //            cust.NAMA = req.Nama;
        //            cust.EMAIL = req.Email;
        //            cust.JENIS_KELAMIN = req.JenisKelamin;
        //            cust.PROFESI = req.Profesi;
        //            cust.TEMPAT_LAHIR = req.TempatLahir;
        //            cust.TANGGAL_LAHIR = req.TanggalLahir;
        //            cust.ALAMAT_DOMISILI = req.Alamat;
        //            cust.PROVINSI = req.Provinsi;
        //            cust.KOTA = req.Kota;
        //            cust.KECAMATAN = req.Kecamatan;
        //            cust.KELURAHAN = req.Kelurahan;
        //            cust.KODE_POS = req.KodePos;
        //            cust.ISACTIVE = true;
        //            cust.USERUPDATE = 0;                 // INT sesuai tipe DB (opsional)
        //            cust.LASTUPDATE = DateTime.UtcNow;
        //            await _db.SaveChangesAsync();

        //            await tx.CommitAsync();
        //            return Ok(new { success = true, message = "Register berhasil. Akun diaktifkan.", customerId = cust.ID_CUST });
        //        }
        //        else
        //        {
        //            // belum ada customer → insert baru & aktifkan langsung
        //            cust = new M_SOB_CUST
        //            {
        //                ID_CUST_OTP = otpRow.ID_CUST_OTP,
        //                NAMA = req.Nama,
        //                EMAIL = req.Email,
        //                JENIS_KELAMIN = req.JenisKelamin,
        //                PROFESI = req.Profesi,
        //                TEMPAT_LAHIR = req.TempatLahir,
        //                TANGGAL_LAHIR = req.TanggalLahir,
        //                ALAMAT_DOMISILI = req.Alamat,
        //                PROVINSI = req.Provinsi,
        //                KOTA = req.Kota,
        //                KECAMATAN = req.Kecamatan,
        //                KELURAHAN = req.Kelurahan,
        //                KODE_POS = req.KodePos,
        //                ISACTIVE = true,
        //                USERUPDATE = 10,                  // INT sesuai tipe DB (opsional)
        //                LASTUPDATE = DateTime.UtcNow
        //            };
        //            _db.M_SOB_CUST.Add(cust);
        //            await _db.SaveChangesAsync();

        //            await tx.CommitAsync();
        //            return Ok(new { success = true, message = "Register berhasil. Akun diaktifkan.", customerId = cust.ID_CUST });
        //        }
        //    }
        //    catch
        //    {
        //        await tx.RollbackAsync();
        //        throw;
        //    }
        //}

        [HttpPost("auth_register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest req)
        {
            using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                // 1️⃣ Dapatkan atau buat M_SOB_CUST_OTP
                var otpRow = await _db.M_SOB_CUST_OTP.FirstOrDefaultAsync(x => x.NO_HP == req.NoHp);
                if (otpRow == null)
                {
                    otpRow = new M_SOB_CUST_OTP
                    {
                        NO_HP = req.NoHp,
                        PIN = req.Pin,
                        OTP = null,
                        REGISTER_DATETIME = DateTime.UtcNow,
                        ATTEMPT = 0,
                        ISBLOCKED = false
                    };
                    _db.M_SOB_CUST_OTP.Add(otpRow);
                    await _db.SaveChangesAsync();
                }
                else
                {
                    otpRow.PIN = req.Pin;
                    otpRow.ATTEMPT = 0;
                    otpRow.ISBLOCKED = false;
                    otpRow.OTP = null;
                    otpRow.REGISTER_DATETIME = DateTime.UtcNow;
                    await _db.SaveChangesAsync();
                }

                // 2️⃣ Upsert ke M_SOB_CUST
                var cust = await _db.M_SOB_CUST.FirstOrDefaultAsync(c => c.ID_CUST_OTP == otpRow.ID_CUST_OTP);

                if (cust != null)
                {
                    if (cust.ISACTIVE == true)
                    {
                        await tx.CommitAsync();
                        return Ok(new { success = true, message = "Akun sudah aktif, silakan login." });
                    }

                    // 🔹 Coba decrypt CONTENT_ENCRYPT jika ada (merge data lama)
                    ProfileResponseDto? existing = null;
                    if (!string.IsNullOrWhiteSpace(cust.CONTENT_ENCRYPT))
                    {
                        try
                        {
                            var decrypted = Encryptor.Decrypt(cust.CONTENT_ENCRYPT);
                            existing = JsonSerializer.Deserialize<ProfileResponseDto>(decrypted);
                        }
                        catch { /* abaikan jika gagal decrypt */ }
                    }

                    // 🔹 Buat data profil baru
                    var newProfile = new ProfileResponseDto
                    {
                        NAMA = req.Nama ?? existing?.NAMA,
                        EMAIL = req.Email ?? existing?.EMAIL,
                        JENIS_KELAMIN = req.JenisKelamin ?? existing?.JENIS_KELAMIN,
                        PROFESI = req.Profesi ?? existing?.PROFESI,
                        TEMPAT_LAHIR = req.TempatLahir ?? existing?.TEMPAT_LAHIR,
                        TANGGAL_LAHIR = req.TanggalLahir ?? existing?.TANGGAL_LAHIR,
                        ALAMAT_DOMISILI = req.Alamat ?? existing?.ALAMAT_DOMISILI,
                        PROVINSI = req.Provinsi ?? existing?.PROVINSI,
                        KOTA = req.Kota ?? existing?.KOTA,
                        KECAMATAN = req.Kecamatan ?? existing?.KECAMATAN,
                        KELURAHAN = req.Kelurahan ?? existing?.KELURAHAN,
                        KODE_POS = req.KodePos ?? existing?.KODE_POS,
                        ISACTIVE = true,
                        USERUPDATE = existing?.ID_CUST ?? 0,
                        LASTUPDATE = DateTime.UtcNow
                    };

                    // 🔹 Encrypt & simpan
                    cust.CONTENT_ENCRYPT = Encryptor.Encrypt(JsonSerializer.Serialize(newProfile));
                    cust.ISACTIVE = true;
                    cust.USERUPDATE = existing?.ID_CUST ?? 0;
                    cust.LASTUPDATE = DateTime.UtcNow;

                    await _db.SaveChangesAsync();
                    await tx.CommitAsync();

                    return Ok(new
                    {
                        success = true,
                        message = "Register berhasil. Akun diaktifkan.",
                        customerId = cust.ID_CUST
                    });
                }
                else
                {
                    // 🔹 Insert baru
                    var profile = new ProfileResponseDto
                    {
                        NAMA = req.Nama,
                        EMAIL = req.Email,
                        JENIS_KELAMIN = req.JenisKelamin,
                        PROFESI = req.Profesi,
                        TEMPAT_LAHIR = req.TempatLahir,
                        TANGGAL_LAHIR = req.TanggalLahir,
                        ALAMAT_DOMISILI = req.Alamat,
                        PROVINSI = req.Provinsi,
                        KOTA = req.Kota,
                        KECAMATAN = req.Kecamatan,
                        KELURAHAN = req.Kelurahan,
                        KODE_POS = req.KodePos,
                        ISACTIVE = true,
                        USERUPDATE = 0,
                        LASTUPDATE = DateTime.UtcNow
                    };

                    var newCust = new M_SOB_CUST
                    {
                        ID_CUST_OTP = otpRow.ID_CUST_OTP,
                        ISACTIVE = true,
                        USERUPDATE = 0,
                        LASTUPDATE = DateTime.UtcNow,
                        CONTENT_ENCRYPT = Encryptor.Encrypt(JsonSerializer.Serialize(profile))
                    };

                    _db.M_SOB_CUST.Add(newCust);
                    await _db.SaveChangesAsync();

                    await tx.CommitAsync();
                    return Ok(new
                    {
                        success = true,
                        message = "Register berhasil. Akun diaktifkan.",
                        customerId = newCust.ID_CUST
                    });
                }
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return Ok(new { success = false, message = ex.Message });
            }
        }


        [HttpPost("auth_sent_otp")]
        public async Task<IActionResult> SendOtp([FromBody] SendOtpRequest req, CancellationToken ct)
        {
            var otpRow = await _db.M_SOB_CUST_OTP.FirstOrDefaultAsync(x => x.NO_HP == req.NoHp, ct);

            // (1) Belum ada: buat OTP baru (tanpa PIN) + KIRIM WA
            if (otpRow == null)
            {
                var newOtp = sobat_backend.Helpers.Encryptor.GenerateOtp(6);

                otpRow = new M_SOB_CUST_OTP
                {
                    NO_HP = req.NoHp,
                    PIN = null,
                    OTP = newOtp,
                    REGISTER_DATETIME = DateTime.UtcNow,
                    ATTEMPT = 1,
                    ISBLOCKED = false
                };
                _db.M_SOB_CUST_OTP.Add(otpRow);
                await _db.SaveChangesAsync(ct);

                // saat create OTP baru
                //var (sent, waResp) = await SendWaOtpAsync(req.NoHp, newOtp, ct);
                var (sent, waResp) = await _waService.SendOtpAsync(req.NoHp, newOtp, ct);


                return Ok(new
                {
                    success = true,
                    message = sent
                        ? "Nomor belum terdaftar. OTP dibuat & dikirim via WhatsApp."
                        : "Nomor belum terdaftar. OTP dibuat namun gagal kirim WhatsApp.",
                    sentViaWa = sent,
                    waResponse = waResp,    // TODO: hapus di production kalau sensitif
                    otpDev = newOtp         // TODO: hapus di production
                });
            }

            if (otpRow.ISBLOCKED == true)
                return Ok(new { success = false, message = "Akun terblokir." });

            // (2) Sudah jadi customer? tidak kirim OTP
            var existsInCustomer = await _db.M_SOB_CUST
                .AnyAsync(c => c.ID_CUST_OTP == otpRow.ID_CUST_OTP, ct);

            if (existsInCustomer)
                return Ok(new { success = true, message = "Akun sudah ada. Silakan login." });

            // (3) Belum jadi customer → refresh OTP + KIRIM WA
            otpRow.ATTEMPT ??= 0;
            otpRow.ATTEMPT++;

            if (otpRow.ATTEMPT >= 5)
            {
                otpRow.ISBLOCKED = true;
                await _db.SaveChangesAsync(ct);
                return Ok(new { success = false, message = "Akun terblokir." });
            }

            var refreshOtp = Encryptor.GenerateOtp(6);
            otpRow.OTP = refreshOtp;
            otpRow.REGISTER_DATETIME = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            // saat refresh OTP
            //var (sent2, waResp2) = await SendWaOtpAsync(req.NoHp, refreshOtp, ct);
            var (sent2, waResp2) = await _waService.SendOtpAsync(req.NoHp, refreshOtp, ct);


            return Ok(new
            {
                success = true,
                message = sent2
                    ? "OTP baru dikirim via WhatsApp. Silakan lanjut registrasi."
                    : "OTP baru dibuat namun gagal kirim WhatsApp.",
                sentViaWa = sent2,
                waResponse = waResp2,   // TODO: hapus di production
                otpDev = refreshOtp     // TODO: hapus di production
            });
        }



        [HttpPost("auth_verify_otp")]
        public async Task<IActionResult> VerifyOtpOnly([FromBody] VerifyOnlyRequest req)
        {
            var row = await _db.M_SOB_CUST_OTP.FirstOrDefaultAsync(x => x.NO_HP == req.NoHp);
            if (row == null) return Ok(new { success = false, message = "Data OTP tidak ditemukan." });
            if (row.ISBLOCKED == true) return Ok(new { success = false, message = "Akun terblokir." });

            if (string.Equals(row.OTP, req.Otp, StringComparison.Ordinal))
            {
                row.OTP = null;        // hapus OTP setelah sukses
                row.ATTEMPT = 0;       // reset percobaan
                await _db.SaveChangesAsync();

                return Ok(new { success = true, message = "OTP valid." });
            }

            row.ATTEMPT = (row.ATTEMPT ?? 0) + 1;
            if (row.ATTEMPT >= 5) row.ISBLOCKED = true;
            await _db.SaveChangesAsync();
            return Ok(new { success = false, message = "OTP salah." });
        }



        //[HttpPost("auth_login")]
        //public async Task<IActionResult> Login([FromBody] LoginRequest req)
        //{
        //    var otpRow = await _db.M_SOB_CUST_OTP.FirstOrDefaultAsync(x => x.NO_HP == req.NoHp);
        //    if (otpRow == null) return Ok(new { success = false, message = "Nomor HP belum terdaftar." });
        //    if (otpRow.ISBLOCKED == true) return Ok(new { success = false, message = "Akun terblokir." });
        //    if (!string.IsNullOrEmpty(otpRow.OTP)) return Ok(new { success = false, message = "Akun belum verifikasi OTP." });

        //    // ✳️ PIN plaintext (tanpa enkripsi)
        //    if (string.IsNullOrEmpty(otpRow.PIN) || otpRow.PIN != req.Pin)
        //    {
        //        // Tidak menambah ATTEMPT sesuai catatan Anda
        //        return Ok(new { success = false, message = "PIN salah." });
        //    }

        //    // reset attempt
        //    otpRow.ATTEMPT = 0;
        //    await _db.SaveChangesAsync();

        //    // ambil data customer
        //    var row = await _db.M_SOB_CUST
        //        .Where(c => c.ID_CUST_OTP == otpRow.ID_CUST_OTP)
        //        .Select(c => new
        //        {
        //            c.ID_CUST,
        //            c.NAMA,
        //            c.EMAIL,
        //            c.PROFESI,
        //            c.JENIS_KELAMIN,
        //            c.TEMPAT_LAHIR,
        //            c.TANGGAL_LAHIR,
        //            c.ALAMAT_DOMISILI,
        //            c.PROVINSI,
        //            c.KOTA,
        //            c.KECAMATAN,
        //            c.KELURAHAN,
        //            c.KODE_POS,
        //            c.ISACTIVE
        //        })
        //        .FirstOrDefaultAsync();

        //    // Pastikan user aktif
        //    if (row == null)
        //    {
        //        return Ok(new { success = false, message = "Akun belum aktif. Lengkapi registrasi." });
        //    }

        //    // Buat access token
        //    var msisdn = NormalizeMsisdn(req.NoHp);
        //    var accessToken = sobat_backend.Helpers.TokenHelper.GenerateJwt(
        //        _cfg, row.ID_CUST, msisdn, out var accessExp);

        //    // Buat refresh token (plain & hash)
        //    var plainRt = sobat_backend.Helpers.TokenHelper.GenerateRefreshTokenPlain();
        //    var rtHash = sobat_backend.Helpers.TokenHelper.ComputeTokenHash(plainRt);

        //    // === SINGLE SESSION PER CUSTOMER ===
        //    // Hapus semua refresh token milik customer ini
        //    await _db.M_SOB_CUST_REFRESH_TOKEN
        //        .Where(t => t.ID_CUST == row.ID_CUST)
        //        .ExecuteDeleteAsync();

        //    // Insert token baru (satu-satunya milik user ini)
        //    var refreshDays = int.Parse(_cfg["Jwt:RefreshTokenDays"] ?? "30");
        //    var rtEntity = new M_SOB_CUST_REFRESH_TOKEN
        //    {
        //        ID_CUST = row.ID_CUST,
        //        TOKENHASH = rtHash,
        //        TOKENSALT = "-",
        //        EXPIRES_AT = DateTime.UtcNow.AddDays(refreshDays),
        //        CREATED_AT = DateTime.UtcNow,
        //        CREATED_BY_IP = HttpContext.Connection.RemoteIpAddress?.ToString(),
        //        USER_AGENT = Request.Headers.UserAgent.ToString(),
        //        IS_REVOKED = false // tidak dipakai lagi, tapi biarkan
        //    };
        //    _db.M_SOB_CUST_REFRESH_TOKEN.Add(rtEntity);
        //    await _db.SaveChangesAsync();

        //    // Kembalikan token + profile
        //    return Ok(new
        //    {
        //        success = true,
        //        message = "Login sukses.",
        //        token = new { accessToken, expiresAtUtc = accessExp },
        //        refreshToken = plainRt,
        //        datacustomer = new
        //        {
        //            row.ID_CUST,
        //            profile = new
        //            {
        //                row.NAMA,
        //                row.EMAIL,
        //                row.PROFESI,
        //                row.JENIS_KELAMIN,
        //                row.TEMPAT_LAHIR,
        //                row.TANGGAL_LAHIR,
        //                row.ALAMAT_DOMISILI,
        //                row.PROVINSI,
        //                row.KOTA,
        //                row.KECAMATAN,
        //                row.KELURAHAN,
        //                row.KODE_POS
        //            }
        //        }
        //    });

        //}

        [HttpPost("auth_login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest req)
        {
            var otpRow = await _db.M_SOB_CUST_OTP.FirstOrDefaultAsync(x => x.NO_HP == req.NoHp);
            if (otpRow == null) return Ok(new { success = false, message = "Nomor HP belum terdaftar." });
            if (otpRow.ISBLOCKED == true) return Ok(new { success = false, message = "Akun terblokir." });
            if (!string.IsNullOrEmpty(otpRow.OTP)) return Ok(new { success = false, message = "Akun belum verifikasi OTP." });

            if (string.IsNullOrEmpty(otpRow.PIN) || otpRow.PIN != req.Pin)
                return Ok(new { success = false, message = "PIN salah." });

            otpRow.ATTEMPT = 0;
            await _db.SaveChangesAsync();

            // 🔹 Ambil customer + decrypt
            var cust = await _db.M_SOB_CUST.FirstOrDefaultAsync(c => c.ID_CUST_OTP == otpRow.ID_CUST_OTP);
            if (cust == null)
                return Ok(new { success = false, message = "Akun belum aktif. Lengkapi registrasi." });

            if (cust.ISACTIVE != true)
                return Ok(new { success = false, message = "Akun belum aktif." });

            ProfileResponseDto? profile = null;
            if (!string.IsNullOrWhiteSpace(cust.CONTENT_ENCRYPT))
            {
                try
                {
                    var decryptedJson = Encryptor.Decrypt(cust.CONTENT_ENCRYPT);
                    profile = JsonSerializer.Deserialize<ProfileResponseDto>(decryptedJson);
                }
                catch
                {
                    // fallback kalau gagal decrypt
                    profile = new ProfileResponseDto
                    {
                        NAMA = cust.NAMA,
                        EMAIL = cust.EMAIL,
                        PROFESI = cust.PROFESI,
                        JENIS_KELAMIN = cust.JENIS_KELAMIN,
                        TEMPAT_LAHIR = cust.TEMPAT_LAHIR,
                        TANGGAL_LAHIR = cust.TANGGAL_LAHIR,
                        ALAMAT_DOMISILI = cust.ALAMAT_DOMISILI,
                        PROVINSI = cust.PROVINSI,
                        KOTA = cust.KOTA,
                        KECAMATAN = cust.KECAMATAN,
                        KELURAHAN = cust.KELURAHAN,
                        KODE_POS = cust.KODE_POS
                    };
                }
            }

            var msisdn = NormalizeMsisdn(req.NoHp);
            var accessToken = TokenHelper.GenerateJwt(_cfg, cust.ID_CUST, msisdn, out var accessExp);

            var plainRt = TokenHelper.GenerateRefreshTokenPlain();
            var rtHash = TokenHelper.ComputeTokenHash(plainRt);

            await _db.M_SOB_CUST_REFRESH_TOKEN
                .Where(t => t.ID_CUST == cust.ID_CUST)
                .ExecuteDeleteAsync();

            _db.M_SOB_CUST_REFRESH_TOKEN.Add(new M_SOB_CUST_REFRESH_TOKEN
            {
                ID_CUST = cust.ID_CUST,
                TOKENHASH = rtHash,
                TOKENSALT = "-",
                EXPIRES_AT = DateTime.UtcNow.AddDays(int.Parse(_cfg["Jwt:RefreshTokenDays"] ?? "30")),
                CREATED_AT = DateTime.UtcNow,
                CREATED_BY_IP = HttpContext.Connection.RemoteIpAddress?.ToString(),
                USER_AGENT = Request.Headers.UserAgent.ToString(),
                IS_REVOKED = false
            });
            await _db.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = "Login sukses.",
                token = new { accessToken, expiresAtUtc = accessExp },
                refreshToken = plainRt,
                datacustomer = new
                {
                    cust.ID_CUST,
                    profile
                }
            });
        }


        // OPTIONAL rate limit (mis. minimal 30 detik antar request)
        private static bool CanSendOtp(DateTime? last, int minSeconds = 30)
            => last == null || DateTime.UtcNow - last.Value >= TimeSpan.FromSeconds(minSeconds);

        // 1) ALWAYS SEND/REFRESH OTP — tidak cek status aktif
        [HttpPost("auth_forgot_pin/request")]
        public async Task<IActionResult> AuthForgotPinRequest([FromBody] ForgotPinRequest req, CancellationToken ct)
        {
            // selaraskan format ke versi lokal untuk DB
            var hpDb = NormalizeMsisdn(req.NoHp);
            if (string.IsNullOrWhiteSpace(hpDb) || hpDb.Length < 10)
                return Ok(new { success = false, message = "Nomor HP tidak valid." });

            var row = await _db.M_SOB_CUST_OTP.FirstOrDefaultAsync(x => x.NO_HP == req.NoHp, ct);

            var newOtp = sobat_backend.Helpers.Encryptor.GenerateOtp(6);

            if (row == null)
            {
                // belum ada -> buat baru + OTP
                row = new M_SOB_CUST_OTP
                {
                    NO_HP = req.NoHp,
                    PIN = null,
                    OTP = newOtp,
                    REGISTER_DATETIME = DateTime.UtcNow,
                    ATTEMPT = 1,
                    ISBLOCKED = false
                };
                _db.M_SOB_CUST_OTP.Add(row);
                await _db.SaveChangesAsync(ct);

                // kirim via WA (pakai req.NoHp “apa adanya” agar to_name = SB-<input user>)
                //var (sent, waResp) = await SendWaOtpAsync(hpDb, newOtp, ct);
                var (sent, waResp) = await _waService.SendOtpAsync(hpDb, newOtp, ct);


                return Ok(new
                {
                    success = true,
                    message = sent ? "OTP dikirim via WhatsApp." : "OTP dibuat, namun gagal kirim WhatsApp.",
                    sentViaWa = sent,
#if DEBUG
                    otpDev = newOtp,
                    waResponse = waResp
#endif
                });
            }

            if (row.ISBLOCKED == true)
                return Ok(new { success = false, message = "Akun terblokir." });

            // (opsional) rate limit (contoh 30 detik)
            if (!CanSendOtp(row.REGISTER_DATETIME, 30))
                return Ok(new { success = false, message = "Tunggu sebentar sebelum minta OTP lagi." });

            // refresh OTP → increment attempt, cek block
            row.ATTEMPT = (row.ATTEMPT ?? 0) + 1;
            if (row.ATTEMPT >= 5)
            {
                row.ISBLOCKED = true;
                await _db.SaveChangesAsync(ct);
                return Ok(new { success = false, message = "Akun terblokir." });
            }

            row.OTP = newOtp;
            row.REGISTER_DATETIME = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            // kirim via WA
            //var (sent2, waResp2) = await SendWaOtpAsync(req.NoHp, newOtp, ct);
            var (sent2, waResp2) = await _waService.SendOtpAsync(req.NoHp, newOtp, ct);


            return Ok(new
            {
                success = true,
                message = sent2 ? "OTP dikirim via WhatsApp." : "OTP dibuat, namun gagal kirim WhatsApp.",
                sentViaWa = sent2,
#if DEBUG
                otpDev = newOtp,
                waResponse = waResp2
#endif
            });
        }


        // ========= 2) VERIFY OTP ONLY (STEP: "Verify OTP") =========
        [HttpPost("auth_forgot_pin/verify")]
        public async Task<IActionResult> AuthForgotPinVerify([FromBody] ForgotPinVerify req)
        {
            var otp = (req.Otp ?? string.Empty).Trim();

            var row = await _db.M_SOB_CUST_OTP.FirstOrDefaultAsync(x => x.NO_HP == req.NoHp);
            if (row == null)
                return Ok(new { success = false, message = "OTP tidak valid atau kedaluwarsa." });

            if (row.ISBLOCKED == true)
                return Ok(new { success = false, message = "Akun terblokir. Hubungi CS." });

            // TTL OTP 5 menit dari REGISTER_DATETIME (yang kamu pakai sebagai 'last OTP sent')
            var expired = row.REGISTER_DATETIME == null ||
                          DateTime.UtcNow - row.REGISTER_DATETIME.Value > TimeSpan.FromMinutes(5);

            if (expired || string.IsNullOrWhiteSpace(row.OTP))
                return Ok(new { success = false, message = "OTP kedaluwarsa. Minta OTP baru." });

            if (!string.Equals(row.OTP, otp, StringComparison.Ordinal))
            {
                row.ATTEMPT = (row.ATTEMPT ?? 0) + 1;
                if (row.ATTEMPT >= 5) row.ISBLOCKED = true;
                await _db.SaveChangesAsync();
                return Ok(new { success = false, message = "OTP salah." });
            }

            // Lolos verifikasi OTP → TIDAK menghapus OTP (dipakai lagi saat /reset)
            row.ATTEMPT = 0;
            await _db.SaveChangesAsync();

            // Di Flutter: set isOtpVerified=true → tampilkan form PIN
            return Ok(new { success = true, message = "OTP valid." });
        }

        // ========= 3) RESET PIN (STEP: "Reset PIN") =========
        [HttpPost("auth_forgot_pin/reset")]
        public async Task<IActionResult> AuthForgotPinReset([FromBody] ForgotPinReset req)
        {
            var otp = (req.Otp ?? string.Empty).Trim();
            var newPin = (req.NewPin ?? string.Empty).Trim();

            if (newPin.Length != 6 || !newPin.All(char.IsDigit))
                return Ok(new { success = false, message = "PIN baru harus 6 digit angka." });

            var row = await _db.M_SOB_CUST_OTP.FirstOrDefaultAsync(x => x.NO_HP == req.NoHp);
            if (row == null)
                return Ok(new { success = false, message = "OTP tidak valid atau kedaluwarsa." });

            if (row.ISBLOCKED == true)
                return Ok(new { success = false, message = "Akun terblokir. Hubungi CS." });

            var expired = row.REGISTER_DATETIME == null ||
                          DateTime.UtcNow - row.REGISTER_DATETIME.Value > TimeSpan.FromMinutes(5);

            if (expired || string.IsNullOrWhiteSpace(row.OTP))
                return Ok(new { success = false, message = "OTP kedaluwarsa. Minta OTP baru." });

            if (!string.Equals(row.OTP, otp, StringComparison.Ordinal))
            {
                row.ATTEMPT = (row.ATTEMPT ?? 0) + 1;
                if (row.ATTEMPT >= 5) row.ISBLOCKED = true;
                await _db.SaveChangesAsync();
                return Ok(new { success = false, message = "OTP salah." });
            }

            // === OTP valid → set PIN baru ===
            // NOTE: Saat ini login kamu masih membandingkan PIN plaintext:
            //   if (otpRow.PIN != req.Pin) -> "PIN salah."
            // Jadi di sini kita simpan plaintext juga agar kompatibel.
            // Kalau mau pakai hash, ganti menjadi:
            //   row.PIN = Security.HashPin(newPin);
            // dan UBAH endpoint login untuk pakai Security.VerifyPin().
            row.PIN = newPin;

            // habiskan OTP & reset counter
            row.OTP = null;
            row.ATTEMPT = 0;
            row.ISBLOCKED = false;
            // opsional: simpan waktu ganti PIN
            row.REGISTER_DATETIME = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return Ok(new { success = true, message = "PIN berhasil direset. Silakan login." });
        }

        [HttpPost("auth_refresh")]
        [AllowAnonymous] // supaya bisa dipanggil saat access token expired
        public async Task<IActionResult> Refresh([FromBody] RefreshRequest req)
        {
            var plainRt = (req.RefreshToken ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(plainRt))
                return Ok(new { success = false, message = "Refresh token kosong." });

            var rtHash = sobat_backend.Helpers.TokenHelper.ComputeTokenHash(plainRt);

            // Temukan token barisnya
            var tokenRow = await _db.M_SOB_CUST_REFRESH_TOKEN
                .FirstOrDefaultAsync(t => t.TOKENHASH == rtHash);

            if (tokenRow == null || tokenRow.EXPIRES_AT <= DateTime.UtcNow)
                return Ok(new { success = false, message = "Refresh token tidak valid atau kedaluwarsa." });

            // Pastikan customer aktif
            var cust = await _db.M_SOB_CUST.FirstOrDefaultAsync(c => c.ID_CUST == tokenRow.ID_CUST);
            if (cust == null || cust.ISACTIVE != true)
                return Ok(new { success = false, message = "Akun tidak aktif." });

            // Terbitkan access token baru
            var accessToken = sobat_backend.Helpers.TokenHelper.GenerateJwt(_cfg, tokenRow.ID_CUST, null, out var accessExp);

            // Generate refresh token baru
            var newPlainRt = sobat_backend.Helpers.TokenHelper.GenerateRefreshTokenPlain();
            var newHash = sobat_backend.Helpers.TokenHelper.ComputeTokenHash(newPlainRt);

            // === SINGLE SESSION PER CUSTOMER ===
            // Hapus semua token customer ini, lalu insert satu yang baru
            await _db.M_SOB_CUST_REFRESH_TOKEN
                .Where(t => t.ID_CUST == tokenRow.ID_CUST)
                .ExecuteDeleteAsync();

            var newRt = new M_SOB_CUST_REFRESH_TOKEN
            {
                ID_CUST = tokenRow.ID_CUST,
                TOKENHASH = newHash,
                TOKENSALT = "-",
                EXPIRES_AT = DateTime.UtcNow.AddDays(int.Parse(_cfg["Jwt:RefreshTokenDays"] ?? "30")),
                CREATED_AT = DateTime.UtcNow,
                CREATED_BY_IP = HttpContext.Connection.RemoteIpAddress?.ToString(),
                USER_AGENT = Request.Headers.UserAgent.ToString(),
                IS_REVOKED = false
            };
            _db.M_SOB_CUST_REFRESH_TOKEN.Add(newRt);
            await _db.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = "Token diperbarui.",
                token = new { accessToken, expiresAtUtc = accessExp },
                refreshToken = newPlainRt
            });
        }

        [HttpPost("auth_logout")]
        [AllowAnonymous]
        public async Task<IActionResult> Logout([FromBody] LogoutRequest req)
        {
            var plainRt = (req.RefreshToken ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(plainRt))
                return Ok(new { success = true, message = "Sesi dihapus (lokal)." });

            var rtHash = sobat_backend.Helpers.TokenHelper.ComputeTokenHash(plainRt);
            var tokenRow = await _db.M_SOB_CUST_REFRESH_TOKEN
                .FirstOrDefaultAsync(t => t.TOKENHASH == rtHash);

            if (tokenRow != null)
            {
                await _db.M_SOB_CUST_REFRESH_TOKEN
                    .Where(t => t.ID_CUST == tokenRow.ID_CUST)
                    .ExecuteDeleteAsync();
            }

            return Ok(new { success = true, message = "Logout berhasil." });
        }


        [HttpPost("auth_delete")]
        public async Task<IActionResult> AuthDelete([FromBody] AuthDeleteRequest req, CancellationToken ct)
        {
            if (req.IdCust <= 0)
                return Ok(new { success = false, message = "ID_CUST tidak valid." });

            using var tx = await _db.Database.BeginTransactionAsync(ct);
            try
            {
                // 1️⃣ Ambil data customer (no tracking agar bisa di-insert ulang ke tabel arsip)
                var cust = await _db.M_SOB_CUST
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.ID_CUST == req.IdCust, ct);

                if (cust == null)
                    return Ok(new { success = false, message = "Customer tidak ditemukan." });

                // 2️⃣ Jika ada CONTENT_ENCRYPT → coba dekripsi jadi ProfileResponseDto
                ProfileResponseDto? decrypted = null;
                if (!string.IsNullOrWhiteSpace(cust.CONTENT_ENCRYPT))
                {
                    try
                    {
                        var decryptedJson = Encryptor.Decrypt(cust.CONTENT_ENCRYPT);
                        decrypted = JsonSerializer.Deserialize<ProfileResponseDto>(decryptedJson);
                    }
                    catch
                    {
                        // Jika gagal decrypt (key lama, rusak, dll.), abaikan & fallback ke kolom biasa
                    }
                }

                // 3️⃣ Ambil OTP terkait (jika ada)
                M_SOB_CUST_OTP? otp = null;
                if (cust.ID_CUST_OTP.HasValue)
                {
                    otp = await _db.M_SOB_CUST_OTP
                        .AsNoTracking()
                        .FirstOrDefaultAsync(o => o.ID_CUST_OTP == cust.ID_CUST_OTP.Value, ct);
                }

                // 4️⃣ Arsipkan OTP terlebih dahulu (jika ada)
                if (otp != null)
                {
                    _db.M_SOB_DELETE_CUST_OTP.Add(new M_SOB_DELETE_CUST_OTP
                    {
                        ID_CUST_OTP = otp.ID_CUST_OTP,
                        NO_HP = otp.NO_HP?.Trim(),
                        PIN = otp.PIN,
                        OTP = otp.OTP,
                        REGISTER_DATETIME = otp.REGISTER_DATETIME,
                        ATTEMPT = otp.ATTEMPT,
                        ISBLOCKED = otp.ISBLOCKED,
                        DELETED_AT = DateTime.UtcNow,
                        DELETED_BY = req.DeletedBy,
                        DELETE_REASON = req.Reason
                    });
                    await _db.SaveChangesAsync(ct);
                }

                // 5️⃣ Arsipkan data customer (prioritas hasil decrypt)
                _db.M_SOB_DELETE_CUST.Add(new M_SOB_DELETE_CUST
                {
                    ID_CUST = cust.ID_CUST,
                    ID_CUST_OTP = cust.ID_CUST_OTP,
                    NAMA = decrypted?.NAMA ?? cust.NAMA,
                    PROFESI = decrypted?.PROFESI ?? cust.PROFESI,
                    EMAIL = decrypted?.EMAIL ?? cust.EMAIL,
                    JENIS_KELAMIN = decrypted?.JENIS_KELAMIN ?? cust.JENIS_KELAMIN,
                    TEMPAT_LAHIR = decrypted?.TEMPAT_LAHIR ?? cust.TEMPAT_LAHIR,
                    TANGGAL_LAHIR = decrypted?.TANGGAL_LAHIR ?? cust.TANGGAL_LAHIR,
                    ALAMAT_DOMISILI = decrypted?.ALAMAT_DOMISILI ?? cust.ALAMAT_DOMISILI,
                    PROVINSI = decrypted?.PROVINSI ?? cust.PROVINSI,
                    KOTA = decrypted?.KOTA ?? cust.KOTA,
                    KECAMATAN = decrypted?.KECAMATAN ?? cust.KECAMATAN,
                    KELURAHAN = decrypted?.KELURAHAN ?? cust.KELURAHAN,
                    KODE_POS = decrypted?.KODE_POS ?? cust.KODE_POS,
                    USERUPDATE = decrypted?.USERUPDATE ?? cust.USERUPDATE,
                    LASTUPDATE = decrypted?.LASTUPDATE ?? cust.LASTUPDATE,
                    ISACTIVE = decrypted?.ISACTIVE ?? cust.ISACTIVE ?? false,
                    DELETED_AT = DateTime.UtcNow,
                    DELETED_BY = req.DeletedBy,
                    DELETE_REASON = req.Reason
                });
                await _db.SaveChangesAsync(ct);

                // 6️⃣ Hapus semua refresh token milik customer
                await _db.M_SOB_CUST_REFRESH_TOKEN
                    .Where(t => t.ID_CUST == cust.ID_CUST)
                    .ExecuteDeleteAsync(ct);

                // 7️⃣ Hapus record utama secara berurutan aman
                await _db.M_SOB_CUST
                    .Where(c => c.ID_CUST == cust.ID_CUST)
                    .ExecuteDeleteAsync(ct);

                if (otp != null)
                {
                    await _db.M_SOB_CUST_OTP
                        .Where(o => o.ID_CUST_OTP == otp.ID_CUST_OTP)
                        .ExecuteDeleteAsync(ct);
                }

                await tx.CommitAsync(ct);
                return Ok(new
                {
                    success = true,
                    message = "Akun terenkripsi & OTP berhasil diarsipkan lalu dihapus.",
                    idCust = req.IdCust
                });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                var baseMsg = ex.GetBaseException()?.Message ?? ex.Message;
                return Ok(new { success = false, message = "Gagal menghapus akun.", error = baseMsg });
            }
        }

        [HttpPost("auth_unblock_accounts")]
        [AllowAnonymous] // atau ganti ke [Authorize(Roles = "Admin")] jika perlu
        public async Task<IActionResult> UnblockAccounts(CancellationToken ct)
        {
            var blockedAccounts = await _db.M_SOB_CUST_OTP
                .Where(x => x.ISBLOCKED == true && (x.ATTEMPT ?? 0) >= 5)
                .ToListAsync(ct);

            if (blockedAccounts.Count == 0)
                return Ok(new { success = false, message = "Tidak ada akun yang perlu dibuka blokirnya." });

            foreach (var acc in blockedAccounts)
            {
                acc.ISBLOCKED = false;
                acc.ATTEMPT = 0;
            }

            await _db.SaveChangesAsync(ct);

            return Ok(new
            {
                success = true,
                message = $"Berhasil membuka blokir {blockedAccounts.Count} akun.",
                details = blockedAccounts.Select(a => new { a.NO_HP })
            });
        }




    }



}

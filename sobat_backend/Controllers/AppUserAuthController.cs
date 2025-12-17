// Controllers/AppUserAuthController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Helpers;
using sobat_backend.Models;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using static AppUserAuthController;

[ApiController]
[Route("api/[controller]")]
public class AppUserAuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _cfg; 
    private readonly IHttpClientFactory _httpClientFactory;

    public AppUserAuthController(AppDbContext db, IConfiguration cfg, IHttpClientFactory httpClientFactory)
    {
        _db = db; _cfg = cfg; _httpClientFactory = httpClientFactory;
    }
    // ===== DTOs =====

    public record AppuserLoginRequest(string WinLoginName, string Password);
    public record ForwardLoginRequest(string WinLoginName, string Password);
    public record AppuserRefreshRequest(string RefreshToken);
    public record AppuserLogoutRequest(string RefreshToken);
    public record AppuserRegisterRequest(
    string WinLoginName,
    string Password,
    string? Nama = null,
    string? Email = null,
    string? Nik = null,
    string? IdDept = null,
    string? Site = null,
    bool? IsActive = true,
    bool? SuperUser = null
    );

    public record AppUserListItemDto(
        int AppUserId,
        string? WinLoginName,
        string? Nama,
        string? Email,
        string? IdDept,
        string? Site,
        bool? IsActive,
        bool? SuperUser,
        DateTime? DateCreated
    );

    public record AppUserDetailDto(
        int AppUserId,
        string? WinLoginName,
        string? Nama,
        string? Email,
        string? Nik,
        string? IdDept,
        string? Site,
        bool? IsActive,
        bool? SuperUser,
        DateTime? DateCreated,
        string? UserCreated
    );

    public record AppUserUpdateRequest(
        string? Nama,
        string? Email,
        string? Nik,
        string? IdDept,
        string? Site,
        bool? IsActive,
        bool? SuperUser,
        string? NewPassword // opsional: jika diisi akan reset password
    );


    // === Password PBKDF2 helpers (sederhana) ===
    static string HashPassword(string pwd)
    {
        using var rng = RandomNumberGenerator.Create();
        var salt = new byte[16]; rng.GetBytes(salt);
        var pbkdf2 = new Rfc2898DeriveBytes(pwd, salt, 100_000, HashAlgorithmName.SHA256);
        var hash = pbkdf2.GetBytes(32);
        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }
    static bool VerifyPassword(string pwd, string stored)
    {
        var p = stored.Split('.');
        if (p.Length != 2) return false;
        var salt = Convert.FromBase64String(p[0]);
        var expected = Convert.FromBase64String(p[1]);
        var pbkdf2 = new Rfc2898DeriveBytes(pwd, salt, 100_000, HashAlgorithmName.SHA256);
        var calc = pbkdf2.GetBytes(32);
        return CryptographicOperations.FixedTimeEquals(expected, calc);
    }

    [HttpPost("auth_login")]
    public async Task<IActionResult> Login([FromBody] AppuserLoginRequest req)
    {
        var win = (req.WinLoginName ?? "").Trim();
        var pass = (req.Password ?? "").Trim();

        var user = await _db.M_SOB_APPUSER.FirstOrDefaultAsync(u => u.WINLOGINNAME == win && (u.ISACTIVE ?? false) == true);
        if (user == null || string.IsNullOrEmpty(user.PASSWORD_HASH) || !VerifyPassword(pass, user.PASSWORD_HASH))
            return Ok(new { success = false, message = "Login gagal." });

        // access token (pakai TokenHelper)
        var accessToken = TokenHelper.GenerateJwtForAppUser(_cfg, user.APPUSER_ID, win, out var accessExp);

        // refresh token (pakai TokenHelper)
        var plainRt = TokenHelper.GenerateRefreshTokenPlain();
        var rtHash = TokenHelper.ComputeTokenHash(plainRt);

        // Single session per appuser: hapus semua token user
        await _db.M_SOB_APPUSER_REFRESH_TOKEN
            .Where(t => t.APPUSER_ID == user.APPUSER_ID)
            .ExecuteDeleteAsync();

        var days = int.Parse(_cfg["Jwt:RefreshTokenDays"] ?? "30");
        var rt = new M_SOB_APPUSER_REFRESH_TOKEN
        {
            APPUSER_ID = user.APPUSER_ID,
            TOKENHASH = rtHash,
            TOKENSALT = "-",
            EXPIRES_AT = DateTime.UtcNow.AddDays(days),
            CREATED_AT = DateTime.UtcNow,
            CREATED_BY_IP = HttpContext.Connection.RemoteIpAddress?.ToString(),
            USER_AGENT = Request.Headers.UserAgent.ToString(),
            IS_REVOKED = false
        };
        _db.M_SOB_APPUSER_REFRESH_TOKEN.Add(rt);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Login sukses.",
            token = new { accessToken, expiresAtUtc = accessExp },
            refreshToken = plainRt,
            appuser = new { user.APPUSER_ID, user.WINLOGINNAME, user.NAMA, user.EMAIL, user.SUPER_USER, user.SITE }
        });
    }

    [HttpPost("auth_refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] AppuserRefreshRequest req)
    {
        var rtPlain = (req.RefreshToken ?? "").Trim();
        if (string.IsNullOrEmpty(rtPlain))
            return Ok(new { success = false, message = "Refresh token kosong." });

        var rtHash = TokenHelper.ComputeTokenHash(rtPlain);
        var row = await _db.M_SOB_APPUSER_REFRESH_TOKEN.FirstOrDefaultAsync(t => t.TOKENHASH == rtHash);
        if (row == null || row.EXPIRES_AT <= DateTime.UtcNow)
            return Ok(new { success = false, message = "Refresh token tidak valid atau kedaluwarsa." });

        var user = await _db.M_SOB_APPUSER.FirstOrDefaultAsync(u => u.APPUSER_ID == row.APPUSER_ID);
        if (user == null || (user.ISACTIVE ?? false) == false)
            return Ok(new { success = false, message = "Akun tidak aktif." });

        var accessToken = TokenHelper.GenerateJwtForAppUser(_cfg, user.APPUSER_ID, user.WINLOGINNAME ?? "", out var accessExp);

        var newRtPlain = TokenHelper.GenerateRefreshTokenPlain();
        var newHash = TokenHelper.ComputeTokenHash(newRtPlain);

        // Single session per appuser: hapus semua token user → insert baru
        await _db.M_SOB_APPUSER_REFRESH_TOKEN
            .Where(t => t.APPUSER_ID == user.APPUSER_ID)
            .ExecuteDeleteAsync();

        var days = int.Parse(_cfg["Jwt:RefreshTokenDays"] ?? "30");
        var newRt = new M_SOB_APPUSER_REFRESH_TOKEN
        {
            APPUSER_ID = user.APPUSER_ID,
            TOKENHASH = newHash,
            TOKENSALT = "-",
            EXPIRES_AT = DateTime.UtcNow.AddDays(days),
            CREATED_AT = DateTime.UtcNow,
            CREATED_BY_IP = HttpContext.Connection.RemoteIpAddress?.ToString(),
            USER_AGENT = Request.Headers.UserAgent.ToString(),
            IS_REVOKED = false
        };
        _db.M_SOB_APPUSER_REFRESH_TOKEN.Add(newRt);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Token diperbarui.",
            token = new { accessToken, expiresAtUtc = accessExp },
            refreshToken = newRtPlain
        });
    }

    [HttpPost("auth_logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout([FromBody] AppuserLogoutRequest req)
    {
        var rtPlain = (req.RefreshToken ?? "").Trim();
        if (!string.IsNullOrEmpty(rtPlain))
        {
            var rtHash = TokenHelper.ComputeTokenHash(rtPlain);
            var row = await _db.M_SOB_APPUSER_REFRESH_TOKEN.FirstOrDefaultAsync(t => t.TOKENHASH == rtHash);
            if (row != null)
            {
                await _db.M_SOB_APPUSER_REFRESH_TOKEN
                    .Where(t => t.APPUSER_ID == row.APPUSER_ID)
                    .ExecuteDeleteAsync();
            }
        }
        return Ok(new { success = true, message = "Logout berhasil." });
    }


    // ===== REGISTER (auto-login) =====
    [HttpPost("auth_register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] AppuserRegisterRequest req)
    {
        var win = (req.WinLoginName ?? "").Trim();
        var pass = (req.Password ?? "").Trim();
        if (string.IsNullOrWhiteSpace(win) || string.IsNullOrWhiteSpace(pass))
            return Ok(new { success = false, message = "WinLoginName & Password wajib diisi." });

        // Cek unik WinLoginName
        var exists = await _db.M_SOB_APPUSER.AnyAsync(u => u.WINLOGINNAME == win);
        if (exists)
            return Ok(new { success = false, message = "WinLoginName sudah terdaftar." });

        // Buat user baru
        var user = new M_SOB_APPUSER
        {
            WINLOGINNAME = win,
            NAMA = req.Nama,
            EMAIL = req.Email,
            NIK = req.Nik,
            ID_DEPT = req.IdDept,
            SITE = req.Site,
            ISACTIVE = req.IsActive ?? true,
            SUPER_USER = req.SuperUser ?? false,
            DATECREATED = DateTime.UtcNow,
            USERCREATED = "api",
            PASSWORD_HASH = HashPassword(pass)
        };
        _db.M_SOB_APPUSER.Add(user);
        await _db.SaveChangesAsync(); // butuh APPUSER_ID
            
        return Ok(new
        {
            success = true,
            message = "Register berhasil.",
            appuser = new
            {
                user.APPUSER_ID,
                user.WINLOGINNAME,
                user.NAMA,
                user.EMAIL,
                user.SUPER_USER,
                user.SITE
            }
        });
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetList(
      [FromQuery] int page = 1,
      [FromQuery] int pageSize = 20,
      [FromQuery] string? q = null,
      [FromQuery] bool? isActive = null,
      [FromQuery] string? sortBy = null,
      [FromQuery] string sortDir = "asc")
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = _db.M_SOB_APPUSER.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(u =>
                (u.WINLOGINNAME ?? "").ToLower().Contains(term) ||
                (u.NAMA ?? "").ToLower().Contains(term) ||
                (u.EMAIL ?? "").ToLower().Contains(term));
        }

        if (isActive.HasValue)
            query = query.Where(u => (u.ISACTIVE ?? false) == isActive.Value);

        // sorting
        bool desc = (sortDir?.ToLower() == "desc");
        query = (sortBy?.ToLower()) switch
        {
            "name" => desc ? query.OrderByDescending(u => u.NAMA) : query.OrderBy(u => u.NAMA),
            "login" => desc ? query.OrderByDescending(u => u.WINLOGINNAME) : query.OrderBy(u => u.WINLOGINNAME),
            "email" => desc ? query.OrderByDescending(u => u.EMAIL) : query.OrderBy(u => u.EMAIL),
            "created" => desc ? query.OrderByDescending(u => u.DATECREATED) : query.OrderBy(u => u.DATECREATED),
            _ => desc ? query.OrderByDescending(u => u.APPUSER_ID) : query.OrderBy(u => u.APPUSER_ID),
        };

        var total = await query.CountAsync();
        var rows = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new AppUserListItemDto(
                u.APPUSER_ID,
                u.WINLOGINNAME,
                u.NAMA,
                u.EMAIL,
                u.ID_DEPT,
                u.SITE,
                u.ISACTIVE,
                u.SUPER_USER,
                u.DATECREATED
            ))
            .ToListAsync();

        return Ok(new { success = true, total, page, pageSize, data = rows });
    }

    // GET api/appusers/5
    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<IActionResult> GetById([FromRoute] int id)
    {
        var u = await _db.M_SOB_APPUSER.AsNoTracking().FirstOrDefaultAsync(x => x.APPUSER_ID == id);
        if (u == null) return NotFound(new { success = false, message = "AppUser tidak ditemukan." });

        var dto = new AppUserDetailDto(
            u.APPUSER_ID,
            u.WINLOGINNAME,
            u.NAMA,
            u.EMAIL,
            u.NIK,
            u.ID_DEPT,
            u.SITE,
            u.ISACTIVE,
            u.SUPER_USER,
            u.DATECREATED,
            u.USERCREATED
        );

        return Ok(new { success = true, data = dto });
    }

    // PUT api/appusers/5
    [HttpPut("{id:int}")]
    [Authorize]
    public async Task<IActionResult> Update([FromRoute] int id, [FromBody] AppUserUpdateRequest req)
    {
        var u = await _db.M_SOB_APPUSER.FirstOrDefaultAsync(x => x.APPUSER_ID == id);
        if (u == null) return NotFound(new { success = false, message = "AppUser tidak ditemukan." });

        // update field yang boleh diubah
        u.NAMA = req.Nama ?? u.NAMA;
        u.EMAIL = req.Email ?? u.EMAIL;
        u.NIK = req.Nik ?? u.NIK;
        u.ID_DEPT = req.IdDept ?? u.ID_DEPT;
        u.SITE = req.Site ?? u.SITE;
        if (req.IsActive.HasValue) u.ISACTIVE = req.IsActive.Value;
        if (req.SuperUser.HasValue) u.SUPER_USER = req.SuperUser.Value;

        if (!string.IsNullOrWhiteSpace(req.NewPassword))
        {
            u.PASSWORD_HASH = HashPassword(req.NewPassword.Trim());
        }

        await _db.SaveChangesAsync();

        return Ok(new { success = true, message = "Data AppUser berhasil diperbarui." });
    }

    [HttpPost("auth_login_forward")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)] 
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> LoginForward([FromBody] ForwardLoginRequest req, CancellationToken ct)
    {
        var username = (req.WinLoginName ?? "").Trim();
        var password = (req.Password ?? "").Trim();
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            return BadRequest(new { success = false, message = "Username & Password wajib diisi." });

        // 1) Call API eksternal
        // 1) Call API eksternal
        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(20);

        // ⚡ Tambahin User-Agent biar Cloudflare ga anggap bot
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
            "(KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36"
        );

        // Catatan: kurang ideal mengirim password di querystring, tapi jika API eksternal memang begitu, kita ikuti.
        //var url = $"https://acum.unichemindo.com/services/api/Login" +
        //          $"?username={Uri.EscapeDataString(username)}&pass={Uri.EscapeDataString(password)}";
        var url = $"https://acum-univlogin-service.azurewebsites.net/api/Login" +
                 $"?username={Uri.EscapeDataString(username)}&pass={Uri.EscapeDataString(password)}";

        HttpResponseMessage resp;
        try
        {
            resp = await client.GetAsync(url, ct);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new { success = false, message = "Login gateway timeout.", detail = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new { success = false, message = "Gagal menghubungi layanan login eksternal.", detail = ex.Message });
        }

        var raw = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new { success = false, message = $"Login eksternal gagal: {(int)resp.StatusCode}", raw });
        }

        // 2) Parse (respons kadang JSON string di dalam JSON)
        Newtonsoft.Json.Linq.JArray arr;
        try
        {
            if (raw.TrimStart().StartsWith("<")) // berarti XML
            {
                // Parsing XML <string> wrapper
                var xml = System.Xml.Linq.XElement.Parse(raw);
                var inner = xml.Value; // ini isinya JSON array string
                arr = Newtonsoft.Json.Linq.JArray.Parse(inner);
            }
            else
            {
                try
                {
                    arr = Newtonsoft.Json.Linq.JArray.Parse(raw);
                }
                catch
                {
                    // Kalau raw adalah JSON string yang mengandung JSON di dalamnya
                    var inner = Newtonsoft.Json.JsonConvert.DeserializeObject<string>(raw);
                    arr = Newtonsoft.Json.Linq.JArray.Parse(inner!);
                }
            }
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new { success = false, message = "Format respons eksternal tidak valid.", detail = ex.Message, raw });
        }


        if (arr.Count == 0)
            return Unauthorized(new { success = false, message = "Login gagal. Data user tidak ditemukan." });

        var u = arr[0]; // asumsi baris pertama
        int appuserId = int.Parse((string?)u["appuser_id"] ?? "0");
        string win = (string?)u["WinLoginName"] ?? username;
        string? nik = (string?)u["NIK"];
        string? nama = (string?)u["Nama"];
        string? email = (string?)u["Email"];
        string? site = (string?)u["id_company"] ?? (string?)u["id_dept"]; // sesuaikan kebutuhanmu
        string? inisial = (string?)u["Inisial"];
        string? nomorKartu = (string?)u["NomorKartu"];
        string? nomorTelp = (string?)u["nomor_telp"];
        string? idCompany = (string?)u["id_company"];
        string? idDept = (string?)u["id_dept"];

        // 3) Role & status aktif dari DB lokal (opsional, contoh)
        //    Sesuaikan dengan tabel kamu. Kalau tidak ada, bisa skip dan default 'user'.
        string role = "user";
        bool? isActive = true;
        bool isAdmin = true;

        try
        {
            var flags = await _db.M_SOB_APPUSER
                .Where(a => a.WINLOGINNAME == win)
                .Select(a => new
                {
                    IsAdmin = a.SUPER_USER,
                    IsActive = a.ISACTIVE ?? true
                })
                .FirstOrDefaultAsync(ct);

            isAdmin = flags?.IsAdmin ?? false;
            isActive = flags?.IsActive ?? true;
            role = isAdmin ? "admin" : "user";
        }
        catch { /* ignore */ }

        // === WAJIB ADA DI LOKAL; JANGAN INSERT JIKA TIDAK ADA ===
        var localUser = await _db.M_SOB_APPUSER
            .FirstOrDefaultAsync(x => x.WINLOGINNAME == win, ct);

        if (localUser == null)
        {
            // hanya beri info — tidak insert
            return Ok(new { success = false, message = "Akun tidak ada, error" });
        }

        if ((localUser.ISACTIVE ?? false) == false)
            return Ok(new { success = false, message = "Akun tidak aktif." });

        // 4) Generate access token via TokenHelper
        var accessToken = TokenHelper.GenerateJwtForAppUser(_cfg, localUser.APPUSER_ID, win, out var accessExp);

        // 5) Single-session: hapus token lama lalu simpan yang baru (hash)
        await _db.M_SOB_APPUSER_REFRESH_TOKEN
            .Where(t => t.APPUSER_ID == localUser.APPUSER_ID)
            .ExecuteDeleteAsync(ct);

        var days = int.Parse(_cfg["Jwt:RefreshTokenDays"] ?? "30");
        var plainRt = TokenHelper.GenerateRefreshTokenPlain();
        var rtHash = TokenHelper.ComputeTokenHash(plainRt);

        _db.M_SOB_APPUSER_REFRESH_TOKEN.Add(new M_SOB_APPUSER_REFRESH_TOKEN
        {
            APPUSER_ID = localUser.APPUSER_ID,
            TOKENHASH = rtHash,
            TOKENSALT = "-",
            EXPIRES_AT = DateTime.UtcNow.AddDays(days),
            CREATED_AT = DateTime.UtcNow,
            CREATED_BY_IP = HttpContext.Connection.RemoteIpAddress?.ToString(),
            USER_AGENT = Request.Headers.UserAgent.ToString(),
            IS_REVOKED = false
        });
        await _db.SaveChangesAsync(ct);

        // 6) Response
        return Ok(new
        {
            success = true,
            message = "Login sukses (forward).",
            token = new { accessToken, expiresAtUtc = accessExp },
            refreshToken = plainRt,
            appuser = new
            {
                localUser.APPUSER_ID,
                WINLOGINNAME = win,
                NAMA = nama,
                EMAIL = email,
                SUPER_USER = localUser.SUPER_USER,
                SITE = site,
                NIK = nik,
                Inisial = inisial,
                NomorKartu = nomorKartu,
                NomorTelp = nomorTelp,
                IdCompany = idCompany,
                IdDept = idDept,
                Role = role,
                IsActive = isActive
            }
        });
    }

}

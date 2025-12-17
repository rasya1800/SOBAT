// Pages/AppUsers/Edit.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using sobat_backend.Helpers;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http; // ← untuk Session
using Microsoft.AspNetCore.DataProtection;


namespace sobat_backend.Pages.AppUsers;

public class EditaddModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;
    public EditaddModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.appusers");
    }

    [BindProperty(SupportsGet = true)]
    public string? Token { get; set; }

    [BindProperty]
    public EditVm Input { get; set; } = new();

    public class EditVm
    {
        public int AppUserId { get; set; }  // 0 = Add, >0 = Edit
        [Display(Name = "Win Login")] public string? WinLoginName { get; set; }
        public string? Nama { get; set; }
        [EmailAddress] public string? Email { get; set; }
        public string? Nik { get; set; }
        [Display(Name = "Dept")] public string? IdDept { get; set; }
        public string? Site { get; set; }
        [Display(Name = "Active")] public bool? IsActive { get; set; } = true;
        [Display(Name = "Super User")] public bool? SuperUser { get; set; }

        [Display(Name = "New Password")]
        [DataType(DataType.Password)]
        public string? NewPassword { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        // Kalau Token tidak ada di URL, coba ambil dari Session
        if (string.IsNullOrWhiteSpace(Token))
        {
            Token = HttpContext.Session.GetString("edit_token");
            // agar tidak “nempel” ke edit berikutnya:
            HttpContext.Session.Remove("edit_token");
        }

        // ADD mode jika token tetap kosong
        if (string.IsNullOrWhiteSpace(Token))
        {
            Input = new EditVm { AppUserId = 0, IsActive = true };
            return Page();
        }

        // EDIT mode: unprotect token -> id
        int id;
        try
        {
            var s = _protector.Unprotect(Token);
            id = int.Parse(s);
        }
        catch
        {
            return NotFound(); // token rusak / tidak valid
        }

        var u = await _db.M_SOB_APPUSER.AsNoTracking()
            .FirstOrDefaultAsync(x => x.APPUSER_ID == id);
        if (u == null) return NotFound();

        Input = new EditVm
        {
            AppUserId = u.APPUSER_ID,
            WinLoginName = u.WINLOGINNAME,
            Nama = u.NAMA,
            Email = u.EMAIL,
            Nik = u.NIK,
            IdDept = u.ID_DEPT,
            Site = u.SITE,
            IsActive = u.ISACTIVE,
            SuperUser = u.SUPER_USER
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        // ADD
        if (Input.AppUserId == 0)
        {
            if (string.IsNullOrWhiteSpace(Input.WinLoginName))
            {
                ModelState.AddModelError(nameof(Input.WinLoginName), "Win Login wajib diisi.");
                return Page();
            }
            if (string.IsNullOrWhiteSpace(Input.NewPassword))
            {
                ModelState.AddModelError(nameof(Input.NewPassword), "Password wajib diisi untuk user baru.");
                return Page();
            }

            var exists = await _db.M_SOB_APPUSER
                .AnyAsync(u => u.WINLOGINNAME == Input.WinLoginName.Trim());
            if (exists)
            {
                ModelState.AddModelError(nameof(Input.WinLoginName), "Win Login sudah terdaftar.");
                return Page();
            }

            var user = new M_SOB_APPUSER
            {
                WINLOGINNAME = Input.WinLoginName!.Trim(),
                NAMA = Input.Nama,
                EMAIL = Input.Email,
                NIK = Input.Nik,
                ID_DEPT = Input.IdDept,
                SITE = Input.Site,
                ISACTIVE = Input.IsActive ?? true,
                SUPER_USER = Input.SuperUser ?? false,
                DATECREATED = DateTime.UtcNow,
                USERCREATED = "ui",
                PASSWORD_HASH = HashPassword(Input.NewPassword!.Trim())
            };
            _db.M_SOB_APPUSER.Add(user);
            await _db.SaveChangesAsync();

            TempData["Message"] = "User baru dibuat.";
            return RedirectToPage("./Index");
        }

        // EDIT
        var u = await _db.M_SOB_APPUSER
            .FirstOrDefaultAsync(x => x.APPUSER_ID == Input.AppUserId);
        if (u == null) return NotFound();

        u.NAMA = Input.Nama;
        u.EMAIL = Input.Email;
        u.NIK = Input.Nik;
        u.ID_DEPT = Input.IdDept;
        u.SITE = Input.Site;
        u.ISACTIVE = Input.IsActive ?? u.ISACTIVE;
        u.SUPER_USER = Input.SuperUser ?? u.SUPER_USER;

        if (!string.IsNullOrWhiteSpace(Input.NewPassword))
            u.PASSWORD_HASH = HashPassword(Input.NewPassword.Trim());

        // --- set siapa & kapan yang mengubah ---
        string modifier =
            User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value // ← WinLoginName yang kamu set saat generate token
            ?? User?.Identity?.Name
            ?? User?.FindFirst(ClaimTypes.Name)?.Value
            ?? "api";

        u.TIMEMODIFIED = DateTime.UtcNow;   // ganti ke DATEUPDATED kalau properti kamu beda
        u.USERMODIFIED = modifier;          // ambil dari klaim JWT (WinLoginName)

        await _db.SaveChangesAsync();
        TempData["Message"] = "Perubahan tersimpan.";
        return RedirectToPage("./Index");
    }

    // sama seperti di controller
    static string HashPassword(string pwd)
    {
        using var rng = RandomNumberGenerator.Create();
        var salt = new byte[16]; rng.GetBytes(salt);
        var pbkdf2 = new Rfc2898DeriveBytes(pwd, salt, 100_000, HashAlgorithmName.SHA256);
        var hash = pbkdf2.GetBytes(32);
        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }
}

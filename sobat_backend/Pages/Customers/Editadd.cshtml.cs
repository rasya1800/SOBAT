using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Dtos;
using sobat_backend.Helpers;
using sobat_backend.Models;
using System.Text.Json;

namespace sobat_backend.Pages.Customers;

public class EditaddModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;

    public EditaddModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.customers");
    }

    [BindProperty(SupportsGet = true)]
    public string? Token { get; set; }

    [BindProperty]
    public Vm Input { get; set; } = new();

    public class Vm
    {
        public int IdCust { get; set; }
        public string? Nama { get; set; }
        public string? JenisKelamin { get; set; }
        public string? Profesi { get; set; }
        public string? Email { get; set; }
        public string? TempatLahir { get; set; }
        public DateTime? TanggalLahir { get; set; }
        public string? NoHp { get; set; }
        public string? AlamatDomisili { get; set; }
        public string? Provinsi { get; set; }
        public string? Kota { get; set; }
        public string? Kecamatan { get; set; }
        public string? Kelurahan { get; set; }
        public string? KodePos { get; set; }
        public bool? IsActive { get; set; } = true;
        public bool? IsBlocked { get; set; }
    }

    private bool TryUnprotectToInt(string? token, out int id)
    {
        id = 0;
        if (string.IsNullOrWhiteSpace(token)) return false;
        try
        {
            var s = _protector.Unprotect(token);
            return int.TryParse(s, out id);
        }
        catch { return false; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        Token ??= HttpContext.Session.GetString("cust_edit_token");
        if (!TryUnprotectToInt(Token, out var id))
        {
            TempData["Message"] = "Sesi edit kadaluwarsa atau tidak valid. Silakan kembali ke daftar lalu klik Edit lagi.";
            Input = new Vm();
            return Page();
        }

        HttpContext.Session.SetInt32("cust_edit_id", id);

        var cust = await _db.M_SOB_CUST.AsNoTracking().FirstOrDefaultAsync(x => x.ID_CUST == id);
        if (cust == null)
        {
            TempData["Message"] = "Customer tidak ditemukan.";
            return Page();
        }

        var otp = (cust.ID_CUST_OTP is int otpId)
            ? await _db.M_SOB_CUST_OTP.AsNoTracking().FirstOrDefaultAsync(o => o.ID_CUST_OTP == otpId)
            : null;

        // 🔹 Decrypt CONTENT_ENCRYPT → ambil profil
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
                // fallback kosong
                profile = new ProfileResponseDto();
            }
        }

        Input = new Vm
        {
            IdCust = cust.ID_CUST,
            Nama = profile?.NAMA,
            JenisKelamin = profile?.JENIS_KELAMIN,
            Profesi = profile?.PROFESI,
            Email = profile?.EMAIL,
            TempatLahir = profile?.TEMPAT_LAHIR,
            TanggalLahir = profile?.TANGGAL_LAHIR,
            NoHp = otp?.NO_HP,
            AlamatDomisili = profile?.ALAMAT_DOMISILI,
            Provinsi = profile?.PROVINSI,
            Kota = profile?.KOTA,
            Kecamatan = profile?.KECAMATAN,
            Kelurahan = profile?.KELURAHAN,
            KodePos = profile?.KODE_POS,
            IsActive = profile?.ISACTIVE ?? cust.ISACTIVE,
            IsBlocked = otp?.ISBLOCKED
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var cust = await _db.M_SOB_CUST.FirstOrDefaultAsync(x => x.ID_CUST == Input.IdCust);
        if (cust == null)
            return NotFound(new { success = false, message = "Akun tidak ditemukan." });

        // 🔹 Decrypt lama
        ProfileResponseDto? existing = null;
        if (!string.IsNullOrWhiteSpace(cust.CONTENT_ENCRYPT))
        {
            try
            {
                var decrypted = Encryptor.Decrypt(cust.CONTENT_ENCRYPT);
                existing = JsonSerializer.Deserialize<ProfileResponseDto>(decrypted);
            }
            catch
            {
                existing = new ProfileResponseDto();
            }
        }

        // 🔹 Merge data baru dari form
        var updated = existing ?? new ProfileResponseDto();
        updated.NAMA = Input.Nama;
        updated.JENIS_KELAMIN = Input.JenisKelamin;
        updated.PROFESI = Input.Profesi;
        updated.EMAIL = Input.Email;
        updated.TEMPAT_LAHIR = Input.TempatLahir;
        updated.TANGGAL_LAHIR = Input.TanggalLahir;
        updated.ALAMAT_DOMISILI = Input.AlamatDomisili;
        updated.PROVINSI = Input.Provinsi;
        updated.KOTA = Input.Kota;
        updated.KECAMATAN = Input.Kecamatan;
        updated.KELURAHAN = Input.Kelurahan;
        updated.KODE_POS = Input.KodePos;
        updated.ISACTIVE = Input.IsActive ?? updated.ISACTIVE;
        updated.LASTUPDATE = DateTime.UtcNow;
        updated.USERUPDATE = HttpContext.Session.GetInt32("appuseR_ID");

        // 🔹 Encrypt kembali dan simpan
        cust.CONTENT_ENCRYPT = Encryptor.Encrypt(JsonSerializer.Serialize(updated));
        cust.ISACTIVE = updated.ISACTIVE;
        cust.LASTUPDATE = updated.LASTUPDATE;
        cust.USERUPDATE = updated.USERUPDATE;

        // 🔹 Update blokir OTP jika ada
        if (cust.ID_CUST_OTP is int otpId2)
        {
            var otp = await _db.M_SOB_CUST_OTP.FirstOrDefaultAsync(o => o.ID_CUST_OTP == otpId2);
            if (otp != null)
                otp.ISBLOCKED = Input.IsBlocked ?? otp.ISBLOCKED;
        }

        await _db.SaveChangesAsync();
        TempData["Message"] = "Data customer berhasil disimpan.";
        return RedirectToPage("./Index");
    }
}

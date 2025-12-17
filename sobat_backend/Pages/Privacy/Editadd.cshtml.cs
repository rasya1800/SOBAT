using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using System.ComponentModel.DataAnnotations;
using sobat_backend.Helpers;

namespace sobat_backend.Pages.Privacy;

public class EditaddModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;
    public EditaddModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.privacy");
    }

    [BindProperty(SupportsGet = true)]
    public string? Token { get; set; }     // ⬅️ token, bukan Id

    [BindProperty]
    public Vm Input { get; set; } = new();

    public class Vm
    {
        public int Id { get; set; }  // 0=Add
        [Required(ErrorMessage = "Judul wajib diisi.")]
        [MaxLength(250)]
        [Display(Name = "Judul")]
        public string? Title { get; set; }            // TITLE_TNC

        [Display(Name = "Deskripsi (HTML)")]
        public string? Desc { get; set; }             // DESC_TNC

        [Display(Name = "Aktif")]
        public bool IsActive { get; set; } = true;    // ISACTIVE

        public int? nourut { get; set; }              // NO_URUT (nullable untuk data lama)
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

        // Ambil token dari session (bukan dari URL)
        Token ??= HttpContext.Session.GetString("privacy_edit_token");

        // === ADD (tanpa token) ===
        if (string.IsNullOrWhiteSpace(Token))
        {
            // pastikan tidak ada token lama nempel
            HttpContext.Session.Remove("privacy_edit_token");
            Input = new Vm { Id = 0, IsActive = true };
            return Page();
        }

        // === EDIT (dengan token) ===
        if (!TryUnprotectToInt(Token, out var id))
        {
            TempData["Message"] = "Sesi edit kadaluwarsa atau tidak valid. Silakan kembali ke daftar lalu klik Edit lagi.";
            Input = new Vm(); // hindari null ref
            return Page();
        }

        HttpContext.Session.SetInt32("privacy_edit_id", id);

        var ent = await _db.Set<M_SOB_PRIVACY>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.ID_ == id);
        if (ent == null)
        {
            TempData["Message"] = "Data tidak ditemukan.";
            Input = new Vm();
            return Page();
        }

        Input = new Vm
        {
            Id = ent.ID_,
            Title = ent.TITLE_TNC,
            Desc = ent.DESC_TNC,
            IsActive = ent.ISACTIVE ?? false,
            nourut = ent.NO_URUT // bisa null untuk data lama; form tetap jalan
        };

        return Page();
    }

    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var now = DateTime.Now;
        var userId = HttpContext.Session.GetInt32("appuseR_ID") ?? 0;

        if (Input.Id == 0)
        {

            var ent = new M_SOB_PRIVACY
            {
                TITLE_TNC = Input.Title,
                DESC_TNC = Input.Desc,
                ISACTIVE = Input.IsActive,
                USERUPDATE = userId,
                LASTUPDATE = now,
                NO_URUT = Input.nourut
            };
            _db.Add(ent);
            await _db.SaveChangesAsync();
            TempData["Message"] = "Privacy policy berhasil dibuat.";
        }
        else
        {
            var ent = await _db.Set<M_SOB_PRIVACY>().FirstOrDefaultAsync(x => x.ID_ == Input.Id);
            if (ent == null)
            {
                TempData["Message"] = "Data tidak ditemukan.";
                return RedirectToPage("./Index");
            }

            ent.TITLE_TNC = Input.Title;
            ent.DESC_TNC = Input.Desc;
            ent.ISACTIVE = Input.IsActive;
            ent.USERUPDATE = userId == 0 ? ent.USERUPDATE : userId;
            ent.LASTUPDATE = now;
            ent.NO_URUT = Input.nourut;

            await _db.SaveChangesAsync();
            TempData["Message"] = "Privacy policy berhasil diperbarui.";
        }

        // Bersihkan token setelah save agar tidak nempel ke "Tambah"
        HttpContext.Session.Remove("privacy_edit_token");
        HttpContext.Session.Remove("privacy_edit_id");

        return RedirectToPage("./Index");
    }

    // Opsional: handler Cancel kalau kamu mau tombol Back POST
    [ValidateAntiForgeryToken]
    public IActionResult OnPostCancel()
    {
        HttpContext.Session.Remove("privacy_edit_token");
        HttpContext.Session.Remove("privacy_edit_id");
        return RedirectToPage("./Index");
    }
}

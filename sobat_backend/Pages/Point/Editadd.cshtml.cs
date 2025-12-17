using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using sobat_backend.Helpers;
using System.ComponentModel.DataAnnotations;

namespace sobat_backend.Pages.Points;

public class EditaddModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;

    public EditaddModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.point");
    }

    // Token via Session (seperti AppUser/Privacy). Fallback: id di URL tetap didukung.
    [BindProperty(SupportsGet = true)] public string? Token { get; set; }
    [BindProperty(SupportsGet = true)] public int? id { get; set; }

    [BindProperty] public Vm Input { get; set; } = new();

    // Info tambahan untuk tampilan (opsional)
    public string ViewOnly_CekTerpakai { get; set; } = "-";
    public DateTime? ViewOnly_LastUpdate { get; set; }

    public class Vm
    {
        public int ID_ { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Point tidak boleh kurang dari 0.")]
        public int POINT { get; set; }

        public string? CODE_ { get; set; }
        public string? TYPE_ { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Nilai Point tidak boleh kurang dari 0.")]
        public int NILAI_POINT { get; set; }

        public int? DISPLAY_POINT { get; set; }
        public string? HADIAH { get; set; }
        public bool? STATUS { get; set; } = true;
        public bool? STATUS_API { get; set; } = true;
        public int? USERUPDATE { get; set; }
    }

    private bool TryUnprotectToInt(string? token, out int val)
    {
        val = 0;
        if (string.IsNullOrWhiteSpace(token)) return false;
        try { var s = _protector.Unprotect(token); return int.TryParse(s, out val); }
        catch { return false; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        // Ambil token dari session jika ada; kalau tak ada, pakai query Token; terakhir fallback ke id.
        Token ??= HttpContext.Session.GetString("point_edit_token");

        int realId = 0;
        if (!string.IsNullOrWhiteSpace(Token) && TryUnprotectToInt(Token, out var idFromTok))
        {
            realId = idFromTok;
        }
        else if (id.HasValue && id.Value > 0)
        {
            realId = id.Value;
        }

        if (realId <= 0)
        {
            // ADD
            Input = new Vm { ID_ = 0, STATUS = true, STATUS_API = true, POINT = 0, NILAI_POINT = 0 };
            return Page();
        }

        // EDIT
        HttpContext.Session.SetInt32("point_edit_id", realId);

        var row = await _db.M_SOB_POINT.AsNoTracking().FirstOrDefaultAsync(x => x.ID_ == realId);
        if (row == null)
        {
            TempData["Message"] = "Data tidak ditemukan.";
            Input = new Vm();
            return Page();
        }

        Input = new Vm
        {
            ID_ = row.ID_,
            POINT = row.POINT,
            CODE_ = row.CODE_,
            TYPE_ = row.TYPE_,
            NILAI_POINT = row.NILAI_POINT,
            DISPLAY_POINT = row.DISPLAY_POINT,
            HADIAH = row.HADIAH,
            STATUS = row.STATUS,
            STATUS_API = row.STATUS_API,
            USERUPDATE = row.USERUPDATE
        };

        var v = await _db.VW_M_SOB_POINT_ACTIVE.AsNoTracking().FirstOrDefaultAsync(x => x.ID_ == realId);
        if (v != null)
        {
            ViewOnly_CekTerpakai = v.CEK_TERPAKAI;
            ViewOnly_LastUpdate = v.LASTUPDATE;
        }

        return Page();
    }

    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OnPostAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        if (Input.POINT < 0)
            ModelState.AddModelError("Input.POINT", "Point tidak boleh kurang dari 0.");
        if (Input.NILAI_POINT < 0)
            ModelState.AddModelError("Input.NILAI_POINT", "Nilai Point tidak boleh kurang dari 0.");

        if (!ModelState.IsValid) return Page();

        var now = DateTime.Now; // sesuaikan dengan zona Anda
        var userId = HttpContext.Session.GetInt32("appuseR_ID") ?? 0;

        if (Input.ID_ == 0)
        {
            var e = new M_SOB_POINT
            {
                POINT = Input.POINT,
                CODE_ = Input.CODE_,
                TYPE_ = Input.TYPE_,
                NILAI_POINT = Input.NILAI_POINT,
                DISPLAY_POINT = Input.DISPLAY_POINT,
                HADIAH = Input.HADIAH,
                STATUS = Input.STATUS ?? false,
                STATUS_API = Input.STATUS_API ?? false,
                USERUPDATE = userId,
                LASTUPDATE = now
            };
            _db.M_SOB_POINT.Add(e);
            await _db.SaveChangesAsync();

            TempData["Message"] = "Point berhasil dibuat.";
        }
        else
        {
            var e = await _db.M_SOB_POINT.FirstOrDefaultAsync(x => x.ID_ == Input.ID_);
            if (e == null) return NotFound();

            e.POINT = Input.POINT;
            e.CODE_ = Input.CODE_;
            e.TYPE_ = Input.TYPE_;
            e.NILAI_POINT = Input.NILAI_POINT;
            e.DISPLAY_POINT = Input.DISPLAY_POINT;
            e.HADIAH = Input.HADIAH;
            e.STATUS = Input.STATUS;
            e.STATUS_API = Input.STATUS_API;
            e.USERUPDATE = userId == 0 ? e.USERUPDATE : userId;
            e.LASTUPDATE = now;

            await _db.SaveChangesAsync();
            TempData["Message"] = "Point berhasil diperbarui.";
        }

        // bersihkan token agar tidak ‘nempel’ saat Add
        HttpContext.Session.Remove("point_edit_token");
        HttpContext.Session.Remove("point_edit_id");

        return RedirectToPage("./Index");
    }
}

using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http; // ← untuk Session
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Helpers;
using sobat_backend.Models;
using System.ComponentModel.DataAnnotations;
using static sobat_backend.Pages.AppUsers.EditaddModel;

namespace sobat_backend.Pages.Itemgroup;

public class EditaddModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;
    public EditaddModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.itemgroup");
    }

    [BindProperty(SupportsGet = true)]

    public string? Token { get; set; }

    public int? Id { get; set; } // null/0 => Add

    [BindProperty]
    public Vm Input { get; set; } = new();

    public class Vm
    {
        public int Id { get; set; } // 0 = Add
        [Display(Name = "GROUP_")] public string? GROUP_ { get; set; }
        [Display(Name = "NAME_GROUP")] public string? NAME_GROUP { get; set; }
        [Display(Name = "PREFIX")] public string? PREFIX { get; set; }
        [Display(Name = "PREFIX_NO")] public int? PREFIX_NO { get; set; }
        [Display(Name = "ISACTIVE")] public bool? ISACTIVE { get; set; } = true;
        [Display(Name = "CREATE_BY")] public int? CREATE_BY { get; set; }
        [Display(Name = "CREATE_DATE")] public DateTime? CREATE_DATE { get; set; }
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

        // Coba ambil token edit dari session
        var token = HttpContext.Session.GetString("itemgroup_edit_token");

        // ===== MODE ADD (tanpa token atau token invalid) =====
        if (string.IsNullOrEmpty(token) || !TryUnprotectToInt(token, out var id))
        {
            var userId = HttpContext.Session.GetInt32("appuseR_ID");
            Input = new Vm
            {
                Id = 0,
                ISACTIVE = true,
                CREATE_BY = userId,                 // ⬅️ diambil dari session
                CREATE_DATE = DateTime.Now
            };
            return Page();
        }

        // ===== MODE EDIT =====
        HttpContext.Session.SetInt32("itemgroup_edit_id", id);

        var e = await _db.Set<M_SOB_ITEM_GROUP>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.ID_ == id);
        if (e == null) return NotFound();

        Input = new Vm
        {
            Id = e.ID_,
            GROUP_ = e.GROUP_,
            NAME_GROUP = e.NAME_GROUP,
            PREFIX = e.PREFIX,
            PREFIX_NO = e.PREFIX_NO,
            ISACTIVE = e.ISACTIVE,
            CREATE_BY = e.CREATE_BY,
            CREATE_DATE = e.CREATE_DATE
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        // normalisasi prefix
        var newPrefix = (Input.PREFIX ?? "").Trim();
        var newPrefixNorm = newPrefix.ToUpperInvariant();

        if (Input.Id == 0)
        {
            // CEK DUPLIKAT (ADD)
            var duplicate = await _db.M_SOB_ITEM_GROUP
                .AsNoTracking()
                .AnyAsync(x => (x.PREFIX ?? "").ToUpper() == newPrefixNorm);

            if (duplicate)
            {
                TempData["Message"] = "PREFIX sudah digunakan oleh item group lain.";
                return Page();
            }

            var userId = HttpContext.Session.GetInt32("appuseR_ID");

            var entity = new M_SOB_ITEM_GROUP
            {
                GROUP_ = Input.GROUP_,
                NAME_GROUP = Input.NAME_GROUP,
                PREFIX = newPrefix,     // simpan yg sudah di-trim
                PREFIX_NO = 0,          // mulai 0, tidak bisa diedit
                ISACTIVE = Input.ISACTIVE ?? false,
                CREATE_BY = userId,
                CREATE_DATE = Input.CREATE_DATE ?? DateTime.Now
            };

            _db.Add(entity);
            await _db.SaveChangesAsync();

            TempData["Message"] = "Item group berhasil dibuat.";
            return RedirectToPage("./Index");
        }

        // EDIT
        var eg = await _db.M_SOB_ITEM_GROUP.FirstOrDefaultAsync(x => x.ID_ == Input.Id);
        if (eg == null) return NotFound();

        // Jika PREFIX boleh berubah: validasi unik juga
        if (!string.Equals((eg.PREFIX ?? "").Trim(), newPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var duplicate = await _db.M_SOB_ITEM_GROUP
                .AsNoTracking()
                .AnyAsync(x => x.ID_ != eg.ID_ && (x.PREFIX ?? "").ToUpper() == newPrefixNorm);

            if (duplicate)
            {
                TempData["Message"] = "PREFIX sudah digunakan oleh item group lain.";
                return Page();
            }

            eg.PREFIX = newPrefix; // atau hapus baris ini bila PREFIX dikunci readonly
        }

        // field lain
        eg.GROUP_ = Input.GROUP_;
        eg.NAME_GROUP = Input.NAME_GROUP;
        // eg.PREFIX_NO TIDAK diubah di Edit
        eg.ISACTIVE = Input.ISACTIVE ?? eg.ISACTIVE;
        eg.CREATE_BY = eg.CREATE_BY;             // biarkan
        eg.CREATE_DATE = Input.CREATE_DATE;      // sesuai kebutuhan

        await _db.SaveChangesAsync();

        TempData["Message"] = "Perubahan tersimpan.";
        return RedirectToPage("./Index");
    }



    public IActionResult OnPostCancel()
    {
        HttpContext.Session.Remove("itemgroup_edit_token");
        HttpContext.Session.Remove("itemgroup_edit_id");
        HttpContext.Session.Remove("itemgroup_edit_mode");
        return RedirectToPage("./Index");
    }
}

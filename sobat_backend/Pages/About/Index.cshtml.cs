using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using System.ComponentModel.DataAnnotations;
using sobat_backend.Helpers;

namespace sobat_backend.Pages.About;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) { _db = db; }

    [BindProperty]
    public Vm Input { get; set; } = new();

    public DateTime? LastUpdate { get; set; }

    public class Vm
    {
        public int Id { get; set; }

        [Display(Name = "Konten (HTML)")]
        public string? AboutDesc { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        // Ambil satu-satunya baris (kalau ada)
        var row = await _db.Set<M_SOB_ABOUT_US>().AsNoTracking()
            .OrderByDescending(x => x.ID_) // jaga-jaga jika pernah ada lebih dari 1
            .FirstOrDefaultAsync();

        if (row != null)
        {
            Input = new Vm { Id = row.ID_, AboutDesc = row.ABOUT_DESC };
            LastUpdate = row.LASTUPDATE;
        }
        else
        {
            Input = new Vm { Id = 0, AboutDesc = "" }; // form kosong → insert saat save
        }

        return Page();
    }

    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OnPostAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r0) return r0;
        if (!ModelState.IsValid) return Page();

        var now = DateTime.Now;
        int? userId = null;
        var uidStr = HttpContext.Session.GetString("UserId");
        if (!string.IsNullOrWhiteSpace(uidStr) && int.TryParse(uidStr, out var uid)) userId = uid;

        // Upsert: jika ada data → update; kalau tidak → insert
        if (Input.Id > 0)
        {
            var ent = await _db.Set<M_SOB_ABOUT_US>().FirstOrDefaultAsync(x => x.ID_ == Input.Id);
            if (ent == null)
            {
                // fallback: kalau baris hilang, treat sebagai insert
                ent = new M_SOB_ABOUT_US();
                _db.Add(ent);
            }
            ent.ABOUT_DESC = Input.AboutDesc;
            ent.USERUPDATE = userId ?? ent.USERUPDATE;
            ent.LASTUPDATE = now;
        }
        else
        {
            // Pastikan benar-benar belum ada baris lain
            var existing = await _db.Set<M_SOB_ABOUT_US>().FirstOrDefaultAsync();
            if (existing != null)
            {
                existing.ABOUT_DESC = Input.AboutDesc;
                existing.USERUPDATE = userId ?? existing.USERUPDATE;
                existing.LASTUPDATE = now;
            }
            else
            {
                var ent = new M_SOB_ABOUT_US
                {
                    ABOUT_DESC = Input.AboutDesc,
                    USERUPDATE = userId ?? 0,
                    LASTUPDATE = now
                };
                _db.Add(ent);
            }
        }

        await _db.SaveChangesAsync();
        TempData["Message"] = "About Us berhasil disimpan.";

        // reload form agar menampilkan LastUpdate terbaru
        return RedirectToPage("/About/Index");
    }
}

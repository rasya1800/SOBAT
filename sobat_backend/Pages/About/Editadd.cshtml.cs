// Pages/About/Editadd.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using System.ComponentModel.DataAnnotations;
using sobat_backend.Helpers;


namespace sobat_backend.Pages.About;

public class EditaddModel : PageModel
{
    private readonly AppDbContext _db;
    public EditaddModel(AppDbContext db) { _db = db; }

    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; } // null/0 => Add

    [BindProperty]
    public Vm Input { get; set; } = new();

    public class Vm
    {
        public int Id { get; set; }

        [Display(Name = "Konten (HTML)")]
        public string? AboutDesc { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
            if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        if (!Id.HasValue || Id.Value == 0)
        {
            Input = new Vm { Id = 0 };
            return Page();
        }

        var ent = await _db.Set<M_SOB_ABOUT_US>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ID_ == Id.Value);

        if (ent == null)
        {
            TempData["Message"] = "Data tidak ditemukan.";
            return RedirectToPage("./Index");
        }

        Input = new Vm
        {
            Id = ent.ID_,
            AboutDesc = ent.ABOUT_DESC
        };

        return Page();
    }

    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        // ambil user id dari session (opsional)
        int? userId = null;
        var userIdStr = HttpContext.Session.GetString("UserId");
        if (!string.IsNullOrWhiteSpace(userIdStr) && int.TryParse(userIdStr, out var uid))
            userId = uid;

        var now = DateTime.Now;

        if (Input.Id == 0) // CREATE
        {
            var ent = new M_SOB_ABOUT_US
            {
                ABOUT_DESC = Input.AboutDesc,
                USERUPDATE = userId ?? 0,
                LASTUPDATE = now
            };
            _db.Add(ent);
            await _db.SaveChangesAsync();

            TempData["Message"] = "About Us berhasil dibuat.";
            return RedirectToPage("./Index");
        }
        else // UPDATE
        {
            var ent = await _db.Set<M_SOB_ABOUT_US>()
                .FirstOrDefaultAsync(x => x.ID_ == Input.Id);

            if (ent == null)
            {
                TempData["Message"] = "Data tidak ditemukan.";
                return RedirectToPage("./Index");
            }

            ent.ABOUT_DESC = Input.AboutDesc;
            ent.USERUPDATE = userId ?? ent.USERUPDATE;
            ent.LASTUPDATE = now;

            await _db.SaveChangesAsync();
            TempData["Message"] = "About Us berhasil diperbarui.";
            return RedirectToPage("./Index");
        }
    }
}

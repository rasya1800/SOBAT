// Pages/TnC/Editadd.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using System.ComponentModel.DataAnnotations;
using sobat_backend.Helpers;

namespace sobat_backend.Pages.TnC;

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

        [Display(Name = "No. Urut")]
        [Range(0, int.MaxValue, ErrorMessage = "No. Urut tidak valid.")]
        public int NoUrut { get; set; }

        [Required(ErrorMessage = "Judul wajib diisi.")]
        [MaxLength(250)]
        [Display(Name = "Judul")]
        public string? Title { get; set; }

        [Display(Name = "Deskripsi (HTML)")]
        public string? DescTnc { get; set; }

        [Display(Name = "Aktif")]
        public bool Status { get; set; } = true;
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        if (!Id.HasValue || Id.Value == 0)
        {
            Input = new Vm { Id = 0, Status = true, NoUrut = 0 };
            return Page();
        }

        var ent = await _db.Set<M_SOB_TERM_AND_CONDITIONS>()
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
            NoUrut = ent.NO_URUT,
            Title = ent.TITLE_TNC,
            DescTnc = ent.DESC_TNC,
            Status = ent.STATUS
        };

        return Page();
    }

    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        // (opsional) ambil user id dari session
        int? userId = null;
        var userIdStr = HttpContext.Session.GetString("UserId");
        if (!string.IsNullOrWhiteSpace(userIdStr) && int.TryParse(userIdStr, out var uid))
            userId = uid;

        var now = DateTime.Now;

        if (Input.Id == 0)
        {
            var ent = new M_SOB_TERM_AND_CONDITIONS
            {
                NO_URUT = Input.NoUrut,
                TITLE_TNC = Input.Title,
                DESC_TNC = Input.DescTnc,
                STATUS = Input.Status,
                USERUPDATE = userId ?? 0,
                LASTUPDATE = now
            };
            _db.Add(ent);
            await _db.SaveChangesAsync();
            TempData["Message"] = "TnC berhasil dibuat.";
            return RedirectToPage("./Index");
        }
        else
        {
            var ent = await _db.Set<M_SOB_TERM_AND_CONDITIONS>()
                .FirstOrDefaultAsync(x => x.ID_ == Input.Id);

            if (ent == null)
            {
                TempData["Message"] = "Data tidak ditemukan.";
                return RedirectToPage("./Index");
            }

            ent.NO_URUT = Input.NoUrut;
            ent.TITLE_TNC = Input.Title;
            ent.DESC_TNC = Input.DescTnc;
            ent.STATUS = Input.Status;
            ent.USERUPDATE = userId ?? ent.USERUPDATE;
            ent.LASTUPDATE = now;

            await _db.SaveChangesAsync();
            TempData["Message"] = "TnC berhasil diperbarui.";
            return RedirectToPage("./Index");
        }
    }
}

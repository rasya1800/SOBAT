using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Helpers;
using sobat_backend.Models;
using System.ComponentModel.DataAnnotations;

namespace sobat_backend.Pages.FAQ;

public class EditaddModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;

    public EditaddModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.faq");
    }

    [BindProperty(SupportsGet = true)]
    public string? Token { get; set; }

    [BindProperty]
    public Vm Input { get; set; } = new();

    public class Vm
    {
        public int Id { get; set; } // 0 = Add

        [Required(ErrorMessage = "Pertanyaan wajib diisi.")]
        [MaxLength(250)]
        public string? Question { get; set; }

        public string? Answer { get; set; }
        public bool IsActive { get; set; } = true;
        public int? nourut { get; set; } // 0 = Add

    }

    private bool TryUnprotectToInt(string? token, out int id)
    {
        id = 0;
        if (string.IsNullOrWhiteSpace(token)) return false;
        try { return int.TryParse(_protector.Unprotect(token), out id); }
        catch { return false; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        // Ambil token dari session (tidak tampil di URL)
        Token ??= HttpContext.Session.GetString("faq_edit_token");

        // ADD (token tidak ada) → form kosong
        if (string.IsNullOrWhiteSpace(Token))
        {
            HttpContext.Session.Remove("faq_edit_token");
            Input = new Vm { Id = 0, IsActive = true };
            return Page();
        }

        // EDIT (token ada) → unprotect & load
        if (!TryUnprotectToInt(Token, out var id))
        {
            TempData["Message"] = "Sesi edit kadaluwarsa atau tidak valid. Silakan kembali ke daftar lalu klik Edit lagi.";
            Input = new Vm();
            return Page();
        }

        HttpContext.Session.SetInt32("faq_edit_id", id);

        var ent = await _db.M_SOB_FAQ.AsNoTracking().FirstOrDefaultAsync(x => x.ID_ == id);
        if (ent == null)
        {
            TempData["Message"] = "Data tidak ditemukan.";
            Input = new Vm();
            return Page();
        }

        Input = new Vm
        {
            Id = ent.ID_,
            Question = ent.QUESTION,
            Answer = ent.ANSWER,
            IsActive = ent.ISACTIVE ?? false,
            nourut = ent.NO_URUT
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
            var ent = new M_SOB_FAQ
            {
                QUESTION = Input.Question,
                ANSWER = Input.Answer,
                ISACTIVE = Input.IsActive,
                USERUPDATE = userId,
                LASTUPDATE = now,
                NO_URUT = Input.nourut
            };
            _db.Add(ent);
            await _db.SaveChangesAsync();
            TempData["Message"] = "FAQ berhasil dibuat.";
        }
        else
        {
            var ent = await _db.M_SOB_FAQ.FirstOrDefaultAsync(x => x.ID_ == Input.Id);
            if (ent == null)
            {
                TempData["Message"] = "Data tidak ditemukan.";
                return RedirectToPage("./Index");
            }

            ent.QUESTION = Input.Question;
            ent.ANSWER = Input.Answer;
            ent.ISACTIVE = Input.IsActive;
            ent.USERUPDATE = userId == 0 ? ent.USERUPDATE : userId;
            ent.LASTUPDATE = now;
            ent.NO_URUT = Input.nourut;

            await _db.SaveChangesAsync();
            TempData["Message"] = "FAQ berhasil diperbarui.";
        }

        // Bersihkan session edit
        HttpContext.Session.Remove("faq_edit_token");
        HttpContext.Session.Remove("faq_edit_id");
        return RedirectToPage("./Index");
    }

    [ValidateAntiForgeryToken]
    public IActionResult OnPostCancel()
    {
        HttpContext.Session.Remove("faq_edit_token");
        HttpContext.Session.Remove("faq_edit_id");
        return RedirectToPage("./Index");
    }
}

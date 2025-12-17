// Pages/Events/Editadd.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;   // <— tambahkan
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using System.Text;
using sobat_backend.Helpers;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;

namespace sobat_backend.Pages.Events;

public class EditaddModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;
    public EditaddModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.events");
    }

    [BindProperty(SupportsGet = true)]
    public string? Token { get; set; } // <-- token, bukan id

    private static readonly string[] AllowedTypes = new[] { "PROMO", "ARTIKEL", "SLIDER" };

    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; } // null/0 => Add

    [BindProperty]
    public Vm Input { get; set; } = new();

    [BindProperty]
    public IFormFile? ImageFile { get; set; }

    [BindProperty]
    public bool RemoveImage { get; set; }

    public string? ImagePreviewDataUrl { get; set; }

    // <-- Options buat dropdown
    public List<SelectListItem> TypeOptions { get; private set; } = new();

    public class Vm
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string Type { get; set; } = "PROMO"; // default baru
        public int? nourut { get; set; }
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

    // Ambil token dari session (dipasang oleh Index -> handler GoEdit)
    Token ??= HttpContext.Session.GetString("event_edit_token");

    // === ADD (tanpa token) ===
    if (string.IsNullOrWhiteSpace(Token))
    {
        // pastikan tidak ada token lama nempel
        HttpContext.Session.Remove("event_edit_token");
        HttpContext.Session.Remove("event_edit_id");

        Input = new Vm { Id = 0, Type = "PROMO" };
        BuildTypeOptions(Input.Type);
        return Page();
    }

    // === EDIT (dengan token) ===
    if (!TryUnprotectToInt(Token, out var id))
    {
        TempData["Message"] = "Sesi edit kadaluwarsa atau tidak valid. Silakan kembali ke daftar lalu klik Edit lagi.";
        Input = new Vm(); // hindari null ref
        BuildTypeOptions(Input.Type);
        return Page();
    }

    HttpContext.Session.SetInt32("event_edit_id", id);

    var ent = await _db.Set<M_SOB_IMAGES>()
        .AsNoTracking()
        .FirstOrDefaultAsync(x => x.ID_ == id);

    if (ent == null)
    {
        TempData["Message"] = "Data tidak ditemukan.";
        Input = new Vm();
        BuildTypeOptions(Input.Type);
        return Page();
    }

    Input = new Vm
    {
        Id = ent.ID_,
        Title = ent.TITLE_IMAGE,
        Description = ent.DESC_IMAGE,
        StartDate = ent.START_DATE,
        EndDate = ent.END_DATE,
        Type = string.IsNullOrWhiteSpace(ent.TYPE_) ? "PROMO" : ent.TYPE_.ToUpperInvariant(),
        nourut = ent.NO_URUT
    };

    ImagePreviewDataUrl = ToDataUrl(ent.IMAGES);
    BuildTypeOptions(Input.Type);
    return Page();
}


    public async Task<IActionResult> OnPostAsync()
    {
        // Pastikan options tersedia saat re-render karena error validasi
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        BuildTypeOptions(Input?.Type);  // penting utk re-render saat error

        if (!ModelState.IsValid) return Page();

        // Validasi type
        Input.Type = (Input.Type ?? "").Trim().ToUpperInvariant();
        if (!AllowedTypes.Contains(Input.Type))
        {
            ModelState.AddModelError("Input.Type", "Type harus salah satu dari: PROMO, ARTIKEL, SLIDER.");
            return Page();
        }

        // Ambil user id dari session kalau ada
        int? userId = null;
        var userIdStr = HttpContext.Session.GetString("UserId");
        if (!string.IsNullOrWhiteSpace(userIdStr) && int.TryParse(userIdStr, out var uid))
            userId = uid;

        M_SOB_IMAGES ent;
        var now = DateTime.Now;

        if (Input.Id == 0) // CREATE
        {
            ent = new M_SOB_IMAGES
            {
                TITLE_IMAGE = Input.Title,
                DESC_IMAGE = Input.Description,
                TYPE_ = Input.Type, // sudah upper & tervalidasi
                START_DATE = Input.StartDate,
                END_DATE = Input.EndDate,
                USERUPDATE = userId ?? 0,
                LASTUPDATE = now,
                NO_URUT = Input.nourut
            };

            if (ImageFile == null || ImageFile.Length == 0)
            {
                ModelState.AddModelError(nameof(ImageFile), "Silakan pilih file gambar.");
                return Page();
            }

            ent.IMAGES = await ReadAllBytesAsync(ImageFile);

            _db.Set<M_SOB_IMAGES>().Add(ent);
            await _db.SaveChangesAsync();

            TempData["Message"] = "Data berhasil dibuat.";
            return RedirectToPage("./Index");
        }
        else // UPDATE
        {
            ent = await _db.Set<M_SOB_IMAGES>()
                .FirstOrDefaultAsync(x => x.ID_ == Input.Id);

            if (ent == null)
            {
                TempData["Message"] = "Data tidak ditemukan.";
                return RedirectToPage("./Index");
            }

            ent.TITLE_IMAGE = Input.Title;
            ent.DESC_IMAGE = Input.Description;
            ent.TYPE_ = Input.Type;
            ent.START_DATE = Input.StartDate;
            ent.END_DATE = Input.EndDate;
            ent.USERUPDATE = userId ?? ent.USERUPDATE;
            ent.LASTUPDATE = now;
            ent.NO_URUT = Input.nourut;

            if (RemoveImage)
            {
                ent.IMAGES = null;
            }
            else if (ImageFile != null && ImageFile.Length > 0)
            {
                ent.IMAGES = await ReadAllBytesAsync(ImageFile);
            }

            await _db.SaveChangesAsync();
            TempData["Message"] = "Data berhasil diperbarui.";
            return RedirectToPage("./Index");
        }
    }

    [ValidateAntiForgeryToken]
    public IActionResult OnPostCancel()
    {
        HttpContext.Session.Remove("event_edit_token");
        HttpContext.Session.Remove("event_edit_id");
        return RedirectToPage("./Index");
    }


    private void BuildTypeOptions(string? selected)
    {
        var sel = (selected ?? "PROMO").ToUpperInvariant();
        TypeOptions = AllowedTypes
            .Select(v => new SelectListItem(text: v, value: v, selected: v.Equals(sel, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    private static async Task<byte[]> ReadAllBytesAsync(IFormFile file)
    {
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        return ms.ToArray();
    }

    private static string? ToDataUrl(byte[]? bytes)
    {
        if (bytes == null || bytes.Length == 0) return null;
        var isSvg = LooksLikeSvg(bytes);
        var mime = isSvg ? "image/svg+xml" : "image/*";
        var b64 = Convert.ToBase64String(bytes);
        return $"data:{mime};base64,{b64}";
    }

    private static bool LooksLikeSvg(byte[] bytes)
    {
        try
        {
            var sampleLen = Math.Min(bytes.Length, 4096);
            var text = Encoding.UTF8.GetString(bytes, 0, sampleLen).TrimStart();
            return !string.IsNullOrEmpty(text) &&
                   text.Length > 3 &&
                   text[0] == '<' &&
                   text.IndexOf("<svg", StringComparison.OrdinalIgnoreCase) >= 0;
        }
        catch { return false; }
    }
}

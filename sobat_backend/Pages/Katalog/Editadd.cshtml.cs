// Pages/Katalog/Editadd.cshtml.cs
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Helpers;
using sobat_backend.Models;
using System.ComponentModel.DataAnnotations;

namespace sobat_backend.Pages.Katalog;

public class EditaddModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;

    public EditaddModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.katalog");
    }

    [BindProperty]
    public Vm Input { get; set; } = new();

    [BindProperty]
    public IFormFile? ImageFile { get; set; }

    [BindProperty]
    public bool RemoveImage { get; set; }

    public string? ImagePreviewDataUrl { get; set; }

    public class Vm
    {
        public int Id { get; set; }

        [Required, Display(Name = "Product Name")]
        public string? NameProduct { get; set; }

        [Display(Name = "Product Link")]
        public string? LinkProduct { get; set; }

        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Display(Name = "Active")]
        public bool Status { get; set; } = true;
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        // Ambil token dari session
        var token = HttpContext.Session.GetString("katalog_edit_token");
        HttpContext.Session.Remove("katalog_edit_token");

        // ADD MODE
        if (string.IsNullOrWhiteSpace(token))
        {
            Input = new Vm(); // default values
            return Page();
        }

        // UNPROTECT
        int id;
        try
        {
            id = int.Parse(_protector.Unprotect(token));
        }
        catch
        {
            TempData["Message"] = "Token tidak valid.";
            return RedirectToPage("./Index");
        }

        var row = await _db.M_SOB_KATALOG.AsNoTracking().FirstOrDefaultAsync(x => x.ID_ == id);
        if (row == null) return NotFound();

        Input = new Vm
        {
            Id = row.ID_,
            NameProduct = row.NAME_PRODUCT,
            LinkProduct = row.LINK_PRODUCT,
            Description = row.DESCRIPTION,
            Status = row.STATUS
        };

        if (row.IMAGE_ is { Length: > 0 })
            ImagePreviewDataUrl = "data:image/*;base64," + Convert.ToBase64String(row.IMAGE_);

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        byte[]? imageBytes = null;
        if (ImageFile is { Length: > 0 })
        {
            using var ms = new MemoryStream();
            await ImageFile.CopyToAsync(ms);
            imageBytes = ms.ToArray();
        }

        // ADD
        if (Input.Id == 0)
        {
            var row = new M_SOB_KATALOG
            {
                NAME_PRODUCT = Input.NameProduct!.Trim(),
                LINK_PRODUCT = string.IsNullOrWhiteSpace(Input.LinkProduct) ? null : Input.LinkProduct.Trim(),
                DESCRIPTION = Input.Description,
                IMAGE_ = imageBytes,
                STATUS = Input.Status,
                LASTUPDATE = DateTime.UtcNow
            };
            _db.Add(row);
            await _db.SaveChangesAsync();

            TempData["Message"] = "Produk baru berhasil ditambahkan.";
            return RedirectToPage("./Index");
        }

        // EDIT
        var data = await _db.M_SOB_KATALOG.FirstOrDefaultAsync(x => x.ID_ == Input.Id);
        if (data == null) return NotFound();

        data.NAME_PRODUCT = Input.NameProduct!.Trim();
        data.LINK_PRODUCT = string.IsNullOrWhiteSpace(Input.LinkProduct) ? null : Input.LinkProduct.Trim();
        data.DESCRIPTION = Input.Description;
        data.STATUS = Input.Status;
        data.LASTUPDATE = DateTime.UtcNow;

        if (RemoveImage)
        {
            data.IMAGE_ = null;
        }
        else if (imageBytes != null)
        {
            data.IMAGE_ = imageBytes;
        }

        await _db.SaveChangesAsync();
        TempData["Message"] = "Perubahan berhasil disimpan.";
        return RedirectToPage("./Index");
    }
}

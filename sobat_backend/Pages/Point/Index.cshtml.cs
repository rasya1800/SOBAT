using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using sobat_backend.Helpers;
using Microsoft.AspNetCore.DataProtection;

namespace sobat_backend.Pages.Point;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;
    // in ctor: _protector = dp.CreateProtector("route-id-protector.point");

    public IndexModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.point");
    }

    // Semuanya bindable via POST (no querystring)
    [BindProperty] public string? Q { get; set; }
    [BindProperty] public bool? Status { get; set; }
    [BindProperty] public bool? StatusApi { get; set; }
    [BindProperty] public string SortBy { get; set; } = "lastupdate";
    [BindProperty] public string SortDir { get; set; } = "desc";
    [BindProperty] public int Page { get; set; } = 1;
    [BindProperty] public int PageSize { get; set; } = 20;

    public int Total { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling((double)Total / PageSize));
    public List<VW_M_SOB_POINT_ACTIVE> Rows { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;
        // Initial load (tanpa parameter di URL)
        return await LoadAsync();
    }

    // POST: tombol Filter
    public async Task<IActionResult> OnPostFilterAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;
        Page = Math.Max(1, Page); // kalau hidden Page=1 dari form filter
        return await LoadAsync();
    }

    // POST: tombol Prev/Next — kirim newPage dari form pagination
    public async Task<IActionResult> OnPostGoPageAsync(int newPage)
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;
        Page = Math.Max(1, newPage);
        return await LoadAsync();
    }

    // ------------------ core loader ------------------
    private async Task<IActionResult> LoadAsync()
    {
        Page = Math.Max(1, Page);
        PageSize = Math.Clamp(PageSize, 1, 200);

        IQueryable<VW_M_SOB_POINT_ACTIVE> q = _db.Set<VW_M_SOB_POINT_ACTIVE>().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim().ToLower();
            q = q.Where(x =>
                (x.CODE_ ?? "").ToLower().Contains(term) ||
                (x.TYPE_ ?? "").ToLower().Contains(term) ||
                (x.HADIAH ?? "").ToLower().Contains(term));
        }
        if (Status.HasValue) q = q.Where(x => (x.STATUS ?? false) == Status.Value);
        if (StatusApi.HasValue) q = q.Where(x => (x.STATUS_API ?? false) == StatusApi.Value);

        bool desc = SortDir.Equals("desc", StringComparison.OrdinalIgnoreCase);
        q = (SortBy?.ToLower()) switch
        {
            "code" => desc ? q.OrderByDescending(x => x.CODE_) : q.OrderBy(x => x.CODE_),
            "type" => desc ? q.OrderByDescending(x => x.TYPE_) : q.OrderBy(x => x.TYPE_),
            "point" => desc ? q.OrderByDescending(x => x.POINT) : q.OrderBy(x => x.POINT),
            "nilai" => desc ? q.OrderByDescending(x => x.NILAI_POINT) : q.OrderBy(x => x.NILAI_POINT),
            "id" => desc ? q.OrderByDescending(x => x.ID_) : q.OrderBy(x => x.ID_),
            _ => desc ? q.OrderByDescending(x => x.LASTUPDATE) : q.OrderBy(x => x.LASTUPDATE),
        };

        Total = await q.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling((double)Total / PageSize));
        Page = Math.Clamp(Page, 1, totalPages);

        Rows = await q.Skip((Page - 1) * PageSize)
                      .Take(PageSize)
                      .ToListAsync();

        return Page();
    }

    // helper untuk Razor (dipakai di hidden input token)
    public string ProtectId(int id)
    {
        // kalau sampai null (misconfig), jangan meledak
        if (_protector == null) return id.ToString();
        return _protector.Protect(id.ToString());
    }

    [ValidateAntiForgeryToken]
    public IActionResult OnPostGoEdit(string token)
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;
        if (string.IsNullOrWhiteSpace(token))
        {
            TempData["Message"] = "Token tidak valid.";
            return RedirectToPage();
        }
        HttpContext.Session.SetString("point_edit_token", token);
        return RedirectToPage("./Editadd"); // tanpa id di URL
    }
}

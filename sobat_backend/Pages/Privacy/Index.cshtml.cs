// Pages/Privacy/Index.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using sobat_backend.Helpers;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;

namespace sobat_backend.Pages.Privacy;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;

    public IndexModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.privacy");
    }
    // Filters
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public bool? OnlyActive { get; set; } = true;
    [BindProperty(SupportsGet = true)] public int Page { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int PageSize { get; set; } = 20;

    public int Total { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling((double)Total / PageSize));
    public List<Row> Rows { get; set; } = new();

    public class Row
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public string? DescPreview { get; set; }
        public bool IsActive { get; set; }
        public DateTime? LastUpdate { get; set; }
        public int? nourut { get; set; }
        public string Token { get; set; } = ""; // ⬅️

    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        Page = Math.Max(1, Page);
        PageSize = Math.Clamp(PageSize, 1, 200);

        IQueryable<M_SOB_PRIVACY> q = _db.Set<M_SOB_PRIVACY>().AsNoTracking();

        if (OnlyActive == true) q = q.Where(x => x.ISACTIVE == true);

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim();
            q = q.Where(x =>
                (x.TITLE_TNC ?? "").Contains(term) ||
                (x.DESC_TNC ?? "").Contains(term));
        }

        Total = await q.CountAsync();

        Rows = await q
            .OrderBy(x => x.NO_URUT)
            .ThenByDescending(x => x.ID_)
            .Skip((Page - 1) * PageSize)
            .Take(PageSize)
            .Select(x => new Row
            {
                Id = x.ID_,
                Title = x.TITLE_TNC,
                DescPreview = MakePreview(x.DESC_TNC, 160),
                IsActive = x.ISACTIVE == true,
                LastUpdate = x.LASTUPDATE,
                nourut = x.NO_URUT
            })
            .ToListAsync();

        // isi token
        foreach (var row in Rows)
            row.Token = _protector.Protect(row.Id.ToString());

        return Page();
    }

    [ValidateAntiForgeryToken]
    public IActionResult OnPostGoEdit(string token)
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        if (string.IsNullOrWhiteSpace(token))
        {
            TempData["Message"] = "Token tidak valid.";
            return RedirectToPage("./Index");
        }

        HttpContext.Session.SetString("privacy_edit_token", token);
        return RedirectToPage("./Editadd"); // tanpa id di URL
    }

    private static string? MakePreview(string? html, int maxLen)
    {
        if (string.IsNullOrEmpty(html)) return null;
        var text = Regex.Replace(html, "<[^>]+>", " ");
        text = Regex.Replace(text, "\\s{2,}", " ").Trim();
        return text.Length <= maxLen ? text : text.Substring(0, maxLen).Trim() + "…";
    }
}

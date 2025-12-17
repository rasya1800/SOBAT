// Pages/TnC/Index.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using System.Text.RegularExpressions;
using sobat_backend.Helpers;


namespace sobat_backend.Pages.TnC;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) { _db = db; }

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
        public int NoUrut { get; set; }
        public string? Title { get; set; }
        public string? DescPreview { get; set; }
        public bool Status { get; set; }
        public DateTime? LastUpdate { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        Page = Math.Max(1, Page);
        PageSize = Math.Clamp(PageSize, 1, 200);

        IQueryable<M_SOB_TERM_AND_CONDITIONS> q = _db.Set<M_SOB_TERM_AND_CONDITIONS>().AsNoTracking();

        if (OnlyActive == true) q = q.Where(x => x.STATUS == true);

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim();
            q = q.Where(x =>
                (x.TITLE_TNC ?? "").Contains(term) ||
                (x.DESC_TNC ?? "").Contains(term));
        }

        Total = await q.CountAsync();

        Rows = await q
            .OrderBy(x => x.NO_URUT)                                  // urut tampil
            .ThenByDescending(x => x.LASTUPDATE ?? DateTime.MinValue)
            .ThenByDescending(x => x.ID_)
            .Skip((Page - 1) * PageSize)
            .Take(PageSize)
            .Select(x => new Row
            {
                Id = x.ID_,
                NoUrut = x.NO_URUT,
                Title = x.TITLE_TNC,
                DescPreview = MakePreview(x.DESC_TNC, 160),
                Status = x.STATUS,
                LastUpdate = x.LASTUPDATE
            })
            .ToListAsync();


        return Page();
    }

    private static string? MakePreview(string? html, int maxLen)
    {
        if (string.IsNullOrEmpty(html)) return null;
        var text = Regex.Replace(html, "<[^>]+>", " ");
        text = Regex.Replace(text, "\\s{2,}", " ").Trim();
        return text.Length <= maxLen ? text : text.Substring(0, maxLen).Trim() + "…";
    }
}

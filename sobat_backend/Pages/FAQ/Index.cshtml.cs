using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using System.Text.RegularExpressions;
using sobat_backend.Helpers;

namespace sobat_backend.Pages.FAQ;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;

    public IndexModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.faq");
    }

    // Filters
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public bool? OnlyActive { get; set; } = true;
    [BindProperty(SupportsGet = true)] public int Page { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int PageSize { get; set; } = 20;

    public int Total { get; set; }
    public List<Row> Rows { get; set; } = new();

    public class Row
    {
        public int Id { get; set; }
        public string? Question { get; set; }
        public string? AnswerPreview { get; set; }
        public bool IsActive { get; set; }
        public DateTime? LastUpdate { get; set; }
        public int? nourut { get; set; }

        public string Token { get; set; } = ""; // ⬅️ token untuk Edit
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        Page = Math.Max(1, Page);
        PageSize = Math.Clamp(PageSize, 1, 200);

        IQueryable<M_SOB_FAQ> q = _db.Set<M_SOB_FAQ>().AsNoTracking();

        if (OnlyActive == true)
            q = q.Where(x => x.ISACTIVE == true);

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim();
            q = q.Where(x =>
                (x.QUESTION ?? "").Contains(term) ||
                (x.ANSWER ?? "").Contains(term));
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
                Question = x.QUESTION,
                AnswerPreview = MakePreview(x.ANSWER, 160),
                IsActive = x.ISACTIVE == true,
                LastUpdate = x.LASTUPDATE,
                nourut = x.NO_URUT
            })
            .ToListAsync();

        // protect id -> token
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

        HttpContext.Session.SetString("faq_edit_token", token);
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

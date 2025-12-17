// Pages/Katalog/Index.cshtml.cs
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Helpers;
using sobat_backend.Models;

namespace sobat_backend.Pages.Katalog;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;

    public IndexModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.katalog");
    }

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public bool? Status { get; set; }
    [BindProperty(SupportsGet = true)] public string? SortBy { get; set; } = "lastupdate";
    [BindProperty(SupportsGet = true)] public string? SortDir { get; set; } = "desc";
    [BindProperty(SupportsGet = true)] public int PageNo { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int PageSize { get; set; } = 20;

    public int Total { get; set; }
    public List<Row> Rows { get; set; } = new();

    public class Row
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Link { get; set; }
        public string? Description { get; set; }
        public bool Status { get; set; }
        public DateTime? LastUpdate { get; set; }
        public string Token { get; set; } = "";
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        PageNo = Math.Max(1, PageNo);
        PageSize = Math.Clamp(PageSize, 1, 200);

        var query = _db.Set<M_SOB_KATALOG>().AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim().ToLower();
            query = query.Where(x =>
                (x.NAME_PRODUCT ?? "").ToLower().Contains(term) ||
                (x.LINK_PRODUCT ?? "").ToLower().Contains(term) ||
                (x.DESCRIPTION ?? "").ToLower().Contains(term));
        }

        if (Status.HasValue)
            query = query.Where(x => x.STATUS == Status.Value);

        bool desc = SortDir?.ToLower() == "desc";
        query = SortBy?.ToLower() switch
        {
            "name" => desc ? query.OrderByDescending(x => x.NAME_PRODUCT) : query.OrderBy(x => x.NAME_PRODUCT),
            "status" => desc ? query.OrderByDescending(x => x.STATUS) : query.OrderBy(x => x.STATUS),
            "lastupdate" => desc ? query.OrderByDescending(x => x.LASTUPDATE) : query.OrderBy(x => x.LASTUPDATE),
            _ => desc ? query.OrderByDescending(x => x.ID_) : query.OrderBy(x => x.ID_),
        };

        Total = await query.CountAsync();

        Rows = await query.Skip((PageNo - 1) * PageSize)
                          .Take(PageSize)
                          .Select(x => new Row
                          {
                              Id = x.ID_,
                              Name = x.NAME_PRODUCT,
                              Link = x.LINK_PRODUCT,
                              Description = x.DESCRIPTION,
                              Status = x.STATUS,
                              LastUpdate = x.LASTUPDATE,
                              Token = _protector.Protect(x.ID_.ToString())
                          })
                          .ToListAsync();

        foreach (var q in Rows)
            q.Token = _protector.Protect(q.Id.ToString());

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

        HttpContext.Session.SetString("katalog_edit_token", token);
        return RedirectToPage("./Editadd");
    }
}

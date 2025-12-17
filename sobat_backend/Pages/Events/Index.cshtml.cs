using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Helpers;
using sobat_backend.Models;

namespace sobat_backend.Pages.Events;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;
    public IndexModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.events");
    }

    // Filters
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public bool? OnlyActive { get; set; } = true;
    [BindProperty(SupportsGet = true)] public int Page { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int PageNo { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int PageSize { get; set; } = 20;

    public int Total { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling((double)Total / PageSize));
    public List<Row> Rows { get; set; } = new();

    public class Row
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Type { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public DateTime? LastUpdate { get; set; }
        public bool IsActive { get; set; }
        public int? nourut { get; set; }
        public string Token { get; set; } = "";
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        PageNo = Math.Max(1, PageNo);
        PageSize = Math.Clamp(PageSize, 1, 200);

        var now = DateTime.Now;

        // Pastikan hanya EVENT
        IQueryable<M_SOB_IMAGES> query = _db.M_SOB_IMAGES.AsNoTracking();

        if (OnlyActive == true)
        {
            query = query.Where(x =>
                (!x.START_DATE.HasValue || x.START_DATE <= now) &&
                (!x.END_DATE.HasValue || x.END_DATE >= now));
        }

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim();
            query = query.Where(x =>
                (x.TITLE_IMAGE ?? "").Contains(term) ||
                (x.DESC_IMAGE ?? "").Contains(term));
        }

        Total = await query.CountAsync();

        var pageData = await query
            .OrderBy(x => x.NO_URUT)
            .ThenByDescending(x => x.ID_)
            .Skip((PageNo - 1) * PageSize)
            .Take(PageSize)
            .Select(x => new {
                x.ID_,
                x.TITLE_IMAGE,
                x.DESC_IMAGE,
                x.TYPE_,
                x.START_DATE,
                x.END_DATE,
                x.LASTUPDATE,
                x.NO_URUT
            })
            .ToListAsync();

        Rows = pageData.Select(x => new Row
        {
            Id = x.ID_,
            Title = x.TITLE_IMAGE,
            Description = x.DESC_IMAGE,
            Type = x.TYPE_,
            StartDate = x.START_DATE,
            EndDate = x.END_DATE,
            LastUpdate = x.LASTUPDATE,
            IsActive = (!x.START_DATE.HasValue || x.START_DATE <= now) &&
                       (!x.END_DATE.HasValue || x.END_DATE >= now),
            nourut = x.NO_URUT,
            Token = _protector.Protect(x.ID_.ToString())
        }).ToList();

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

        HttpContext.Session.SetString("event_edit_token", token);
        return RedirectToPage("./Editadd"); // Edit page membaca token dari session
    }
}

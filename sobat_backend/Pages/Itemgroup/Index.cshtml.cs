// Pages/Itemgroup/Index.cshtml.cs
using Azure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http; // ← untuk Session
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Helpers;
using sobat_backend.Models;

namespace sobat_backend.Pages.Itemgroup;

public class IndexModel : PageModel
{

    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;
    public IndexModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.itemgroup");
    }

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool? IsActive { get; set; }

    [BindProperty(SupportsGet = true)]
    public string SortBy { get; set; } = "lastupdate";

    [BindProperty(SupportsGet = true)]
    public string SortDir { get; set; } = "desc";
    [BindProperty(SupportsGet = true)] public int PageNo { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int PageSize { get; set; } = 20;

    public int Total { get; set; }

    public List<Row> Rows { get; set; } = new();

    public class Row
    {
        public int ID_ { get; set; }
        public string? GROUP_ { get; set; }
        public string? NAME_GROUP { get; set; }
        public string? PREFIX { get; set; }
        public int PREFIX_NO { get; set; }
        public bool ISACTIVE { get; set; }
        public DateTime? CREATE_DATE { get; set; }
        public string Token { get; set; } = "";   // ⬅️ token untuk link Edit

    }

    public async Task<IActionResult> OnGetAsync()
    {
        // Jika memerlukan autentikasi/session
        // if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        PageNo = Math.Max(1, PageNo);
        PageSize = Math.Clamp(PageSize, 1, 200);

        var query = _db.Set<M_SOB_ITEM_GROUP>().AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim().ToLower();
            query = query.Where(x =>
                (x.GROUP_ ?? "").ToLower().Contains(term) ||
                (x.NAME_GROUP ?? "").ToLower().Contains(term) ||
                (x.PREFIX ?? "").ToLower().Contains(term));
        }

        if (IsActive.HasValue)
        {
            query = query.Where(x => x.ISACTIVE == IsActive.Value);
        }

        bool desc = SortDir.ToLower() == "desc";

        query = SortBy.ToLower() switch
        {
            "group" => desc ? query.OrderByDescending(x => x.GROUP_) : query.OrderBy(x => x.GROUP_),
            "name" => desc ? query.OrderByDescending(x => x.NAME_GROUP) : query.OrderBy(x => x.NAME_GROUP),
            "prefix" => desc ? query.OrderByDescending(x => x.PREFIX) : query.OrderBy(x => x.PREFIX),
            "prefixno" => desc ? query.OrderByDescending(x => x.PREFIX_NO) : query.OrderBy(x => x.PREFIX_NO),
            "id" => desc ? query.OrderByDescending(x => x.ID_) : query.OrderBy(x => x.ID_),
            _ => desc ? query.OrderByDescending(x => x.CREATE_DATE) : query.OrderBy(x => x.CREATE_DATE),
        };

        Total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling((double)Total / PageSize));
        PageNo = Math.Clamp(PageNo, 1, totalPages);

        Rows = await query
            .Skip((PageNo - 1) * PageSize)
            .Take(PageSize)
            .Select(x => new Row
            {
                ID_ = x.ID_,
                GROUP_ = x.GROUP_,
                NAME_GROUP = x.NAME_GROUP,
                PREFIX = x.PREFIX,
                PREFIX_NO = x.PREFIX_NO ?? 0,
                ISACTIVE = x.ISACTIVE ?? false,
                CREATE_DATE = x.CREATE_DATE
            })
            .ToListAsync();

        foreach (var q in Rows)
            q.Token = _protector.Protect(q.ID_.ToString());

        return Page();
    }

    [ValidateAntiForgeryToken]
    public IActionResult OnPostGoEdit(string token)
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        // simpan token di session lalu redirect ke Edit tanpa parameter
        if (string.IsNullOrWhiteSpace(token))
        {
            TempData["Message"] = "Token tidak valid.";
            return RedirectToPage("./Index");
        }

        HttpContext.Session.SetString("itemgroup_edit_token", token);
        HttpContext.Session.SetString("itemgroup_edit_mode", "1"); // <-- FLAG EDIT


        return RedirectToPage("./Editadd");
    }
}

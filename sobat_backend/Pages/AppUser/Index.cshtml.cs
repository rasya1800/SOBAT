using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using sobat_backend.Helpers;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http; // ← untuk Session
namespace sobat_backend.Pages.AppUsers;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IDataProtector _protector;
    public IndexModel(AppDbContext db, IDataProtectionProvider dp)
    {
        _db = db;
        _protector = dp.CreateProtector("route-id-protector.appusers");
    }

    // input query
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public bool? IsActive { get; set; }

    // GANTI: Page -> PageNo (hindari konflik dengan route value "page")
    [BindProperty(SupportsGet = true)] public int PageNo { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int PageSize { get; set; } = 20;

    [BindProperty(SupportsGet = true)] public string? SortBy { get; set; } = "created"; // created|name|email|site|login|dept|super|id
    [BindProperty(SupportsGet = true)] public string SortDir { get; set; } = "desc";     // asc|desc

    public int Total { get; set; }
    public List<Row> Rows { get; set; } = new();

    public class Row
    {
        public int AppUserId { get; set; }
        public string? WinLoginName { get; set; }
        public string? Nama { get; set; }
        public string? Email { get; set; }
        public string? idDept { get; set; }
        public string? Site { get; set; }
        public bool? IsActive { get; set; }
        public bool? SuperUser { get; set; }
        public DateTime? DateCreated { get; set; }
        public string Token { get; set; } = "";   // ⬅️ token untuk link Edit
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        PageNo = Math.Max(1, PageNo);
        PageSize = Math.Clamp(PageSize, 1, 200);

        var query = _db.Set<M_SOB_APPUSER>().AsNoTracking();

        // filter
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim().ToLower();
            query = query.Where(x =>
                (x.WINLOGINNAME ?? "").ToLower().Contains(term) ||
                (x.NAMA ?? "").ToLower().Contains(term) ||
                (x.EMAIL ?? "").ToLower().Contains(term) ||
                (x.NIK ?? "").ToLower().Contains(term) ||
                (x.ID_DEPT ?? "").ToLower().Contains(term) ||
                (x.SITE ?? "").ToLower().Contains(term));
        }

        if (IsActive.HasValue)
            query = query.Where(x => (x.ISACTIVE ?? false) == IsActive.Value);

        // sorting
        bool desc = SortDir.Equals("desc", StringComparison.OrdinalIgnoreCase);
        query = (SortBy ?? "created").ToLower() switch
        {
            "name" => desc ? query.OrderByDescending(x => x.NAMA) : query.OrderBy(x => x.NAMA),
            "email" => desc ? query.OrderByDescending(x => x.EMAIL) : query.OrderBy(x => x.EMAIL),
            "site" => desc ? query.OrderByDescending(x => x.SITE) : query.OrderBy(x => x.SITE),
            "login" => desc ? query.OrderByDescending(x => x.WINLOGINNAME) : query.OrderBy(x => x.WINLOGINNAME),
            "dept" => desc ? query.OrderByDescending(x => x.ID_DEPT) : query.OrderBy(x => x.ID_DEPT),
            "super" => desc ? query.OrderByDescending(x => x.SUPER_USER) : query.OrderBy(x => x.SUPER_USER),
            "id" => desc ? query.OrderByDescending(x => x.APPUSER_ID) : query.OrderBy(x => x.APPUSER_ID),
            _ => desc ? query.OrderByDescending(x => x.DATECREATED) : query.OrderBy(x => x.DATECREATED),
        };

        // total + clamp halaman
        Total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling((double)Total / PageSize));
        PageNo = Math.Clamp(PageNo, 1, totalPages);

        // paging + projection
        Rows = await query
            .Skip((PageNo - 1) * PageSize)
            .Take(PageSize)
            .Select(x => new Row
            {
                AppUserId = x.APPUSER_ID,
                WinLoginName = x.WINLOGINNAME,
                Nama = x.NAMA,
                Email = x.EMAIL,
                idDept = x.ID_DEPT,
                Site = x.SITE,
                IsActive = x.ISACTIVE,
                SuperUser = x.SUPER_USER,
                DateCreated = x.DATECREATED
            })
            .ToListAsync();


        foreach (var q in Rows)
            q.Token = _protector.Protect(q.AppUserId.ToString());

        return Page();
    }


    [ValidateAntiForgeryToken]
    public IActionResult OnPostGoEdit(string token)
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        // simpan token di session lalu redirect ke Edit tanpa parameter
        HttpContext.Session.SetString("edit_token", token);
        return RedirectToPage("./Editadd");
    }
}

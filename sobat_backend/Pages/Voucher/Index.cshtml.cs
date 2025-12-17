using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using System.Text;
using System.Text.RegularExpressions;
using sobat_backend.Helpers;


namespace sobat_backend.Pages.Vouchers;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string SortBy { get; set; } = "lastupdate";
    [BindProperty(SupportsGet = true)] public string SortDir { get; set; } = "desc";
    [BindProperty(SupportsGet = true)] public int Page { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int PageSize { get; set; } = 20;

    public int Total { get; set; }
    public List<Row> Rows { get; set; } = new();

    public class Row
    {
        public string? IdGenerate { get; set; }
        public int? GroupId { get; set; }
        public string? Product { get; set; }     // NAME_GROUP
        public string? Ukuran { get; set; }      // GROUP_
        public string? Prefix { get; set; }      // PREFIX-PREFIX_NO
        public int JumlahVoucher { get; set; }
        public int? UserUpdate { get; set; }     // CREATE_BY (latest)
        public DateTime? LastUpdate { get; set; } // MAX(CREATE_DATE)
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        Page = Math.Max(1, Page);
        PageSize = Math.Clamp(PageSize, 1, 200);

        // base: group by batch (ID_GENERATE + ID_GROUP)
        var grouped =
            from v in _db.M_SOB_VOUCHER.AsNoTracking()
            group v by new { v.ID_GENERATE, v.ID_GROUP } into g
            select new
            {
                g.Key.ID_GENERATE,
                g.Key.ID_GROUP,
                Count = g.Count(),
                LastUpdate = g.Max(x => x.CREATE_DATE),
                AnyCreateBy = g.Max(x => x.CREATE_BY) // pakai salah satu, biasanya latest user
            };

        // join ke item group untuk ambil product/ukuran/prefix
        var query =
            from g in grouped
            join ig in _db.M_SOB_ITEM_GROUP.AsNoTracking()
                on g.ID_GROUP equals ig.ID_ into igJoin
            from ig in igJoin.DefaultIfEmpty()
            select new Row
            {
                IdGenerate = g.ID_GENERATE,
                GroupId = g.ID_GROUP,
                Product = ig != null ? ig.NAME_GROUP : null,
                Ukuran = ig != null ? ig.GROUP_ : null,
                Prefix = ig != null
                    ? (ig.PREFIX ?? "") + (ig.PREFIX_NO != null ? "-" + ig.PREFIX_NO.Value.ToString("00") : "")
                    : null,
                JumlahVoucher = g.Count,
                UserUpdate = g.AnyCreateBy,
                LastUpdate = g.LastUpdate
            };

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim().ToLower();
            query = query.Where(x =>
                (x.IdGenerate ?? "").ToLower().Contains(term) ||
                (x.Product ?? "").ToLower().Contains(term) ||
                (x.Ukuran ?? "").ToLower().Contains(term) ||
                (x.Prefix ?? "").ToLower().Contains(term) ||
                (x.GroupId != null && x.GroupId.ToString()!.Contains(term)));
        }

        bool desc = SortDir.Equals("desc", StringComparison.OrdinalIgnoreCase);
        query = (SortBy?.ToLower()) switch
        {
            "idgen" => desc ? query.OrderByDescending(x => x.IdGenerate) : query.OrderBy(x => x.IdGenerate),
            "groupid" => desc ? query.OrderByDescending(x => x.GroupId) : query.OrderBy(x => x.GroupId),
            "product" => desc ? query.OrderByDescending(x => x.Product) : query.OrderBy(x => x.Product),
            "jumlah" => desc ? query.OrderByDescending(x => x.JumlahVoucher) : query.OrderBy(x => x.JumlahVoucher),
            _ => desc ? query.OrderByDescending(x => x.LastUpdate) : query.OrderBy(x => x.LastUpdate),
        };

        Total = await query.CountAsync();
        Rows = await query.Skip((Page - 1) * PageSize).Take(PageSize).ToListAsync();


        return Page();
    }

    // Export semua voucher di batch ID_GENERATE (CSV sederhana)
    //public async Task<IActionResult> OnPostExportAsync(string idGenerate)
    //{
    //    if (string.IsNullOrWhiteSpace(idGenerate))
    //        return RedirectToPage();

    //    var rows = await _db.M_SOB_VOUCHER.AsNoTracking()
    //        .Where(v => v.ID_GENERATE == idGenerate)
    //        .OrderBy(v => v.ID_VOUCHER)
    //        .Select(v => new
    //        {
    //            v.ID_VOUCHER,
    //            v.ID_GENERATE,
    //            v.CODE_VOUCHER,
    //            v.POIN,
    //            v.ISUSED,
    //            v.CREATE_BY,
    //            v.CREATE_DATE,
    //            v.REDEEM_BY,
    //            v.REDEEM_DATE
    //        })
    //        .ToListAsync();

    //    var sb = new StringBuilder();
    //    sb.AppendLine("ID_VOUCHER,ID_GENERATE,CODE_VOUCHER,POIN,ISUSED,CREATE_BY,CREATE_DATE,REDEEM_BY,REDEEM_DATE");
    //    foreach (var r in rows)
    //    {
    //        string esc(string? s) => s == null ? "" : "\"" + s.Replace("\"", "\"\"") + "\"";
    //        sb.AppendLine(string.Join(",",
    //            r.ID_VOUCHER,
    //            esc(r.ID_GENERATE),
    //            esc(r.CODE_VOUCHER),
    //            r.POIN,
    //            r.ISUSED == true ? 1 : 0,
    //            r.CREATE_BY,
    //            r.CREATE_DATE?.ToString("yyyy-MM-dd HH:mm:ss"),
    //            r.REDEEM_BY,
    //            r.REDEEM_DATE?.ToString("yyyy-MM-dd HH:mm:ss")));
    //    }

    //    var bytes = Encoding.UTF8.GetBytes(sb.ToString());
    //    var fileName = $"voucher_{Regex.Replace(idGenerate, @"\W", "")}.csv";
    //    return File(bytes, "text/csv", fileName);
    //}
}

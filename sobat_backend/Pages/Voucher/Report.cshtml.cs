using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using System.ComponentModel.DataAnnotations;

namespace sobat_backend.Pages.Voucher;

public class ReportModel : PageModel
{
    private readonly AppDbContext _db;
    public ReportModel(AppDbContext db) => _db = db;

    public List<Row> NameGroupSummary { get; set; } = new();
    public List<Row> GroupSummary { get; set; } = new();
    public List<Row> BatchSummary { get; set; } = new();

    public class Row
    {
        public string ItemGroup { get; set; } = "-";   // NAME_GROUP
        public string Group { get; set; } = "-";       // GROUP_
        public string IdGenerate { get; set; } = "-";  // Batch
        public int TotalVoucher { get; set; }
        public int SudahDipakai { get; set; }
        public int BelumDipakai { get; set; }
        public DateTime? TanggalCetak { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var query =
            from g in _db.M_SOB_ITEM_GROUP
            join v in _db.M_SOB_VOUCHER on g.ID_ equals v.ID_GROUP
            select new { g.NAME_GROUP, g.GROUP_, v.ID_GENERATE, v.ISUSED, v.CREATE_DATE };

        // Level 1: Nama Group
        NameGroupSummary = await query
            .GroupBy(x => x.NAME_GROUP)
            .Select(grp => new Row
            {
                ItemGroup = grp.Key,
                TotalVoucher = grp.Count(),
                SudahDipakai = grp.Count(x => x.ISUSED == true),
                BelumDipakai = grp.Count(x => x.ISUSED == false),
                TanggalCetak = grp.Min(x => x.CREATE_DATE)
            }).ToListAsync();

        // Level 2: Group per Nama Group
        GroupSummary = await query
            .GroupBy(x => new { x.NAME_GROUP, x.GROUP_ })
            .Select(grp => new Row
            {
                ItemGroup = grp.Key.NAME_GROUP,
                Group = grp.Key.GROUP_,
                TotalVoucher = grp.Count(),
                SudahDipakai = grp.Count(x => x.ISUSED == true),
                BelumDipakai = grp.Count(x => x.ISUSED == false),
                TanggalCetak = grp.Min(x => x.CREATE_DATE)
            }).ToListAsync();

        // Level 3: Batch per Group + Nama Group
        BatchSummary = await query
            .GroupBy(x => new { x.NAME_GROUP, x.GROUP_, x.ID_GENERATE })
            .Select(grp => new Row
            {
                ItemGroup = grp.Key.NAME_GROUP,
                Group = grp.Key.GROUP_,
                IdGenerate = grp.Key.ID_GENERATE,
                TotalVoucher = grp.Count(),
                SudahDipakai = grp.Count(x => x.ISUSED == true),
                BelumDipakai = grp.Count(x => x.ISUSED == false),
                TanggalCetak = grp.Min(x => x.CREATE_DATE)
            }).ToListAsync();

        return Page();
    }

    public async Task<FileResult> OnGetExportCsv()
    {
        var query =
            from g in _db.M_SOB_ITEM_GROUP
            join v in _db.M_SOB_VOUCHER on g.ID_ equals v.ID_GROUP
            group v by new { g.NAME_GROUP, g.GROUP_, v.ID_GENERATE } into grp
            select new
            {
                NameGroup = grp.Key.NAME_GROUP,
                Group = grp.Key.GROUP_,
                IdGenerate = grp.Key.ID_GENERATE,
                Total = grp.Count(),
                Used = grp.Count(x => x.ISUSED == true),
                Unused = grp.Count(x => x.ISUSED == false),
                Tanggal = grp.Min(x => x.CREATE_DATE)
            };

        var rows = await query.ToListAsync();

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("NamaGroup,Group,IdGenerate,TotalVoucher,SudahDipakai,BelumDipakai,TanggalCetak");

        foreach (var r in rows)
        {
            sb.AppendLine($"{r.NameGroup},{r.Group},{r.IdGenerate},{r.Total},{r.Used},{r.Unused},{r.Tanggal:yyyy-MM-dd}");
        }

        var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
        return File(bytes, "text/csv", $"VoucherReport_{DateTime.Now:yyyyMMddHHmm}.csv");
    }

}
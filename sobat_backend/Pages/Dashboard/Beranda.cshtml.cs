using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Helpers;
using sobat_backend.Models;
using System.Text.Json;

namespace sobat_backend.Pages.Dashboard;

public class BerandaModel : PageModel
{
    private readonly AppDbContext _db;
    public BerandaModel(AppDbContext db) => _db = db;

    [BindProperty(SupportsGet = true)] public string Period { get; set; } = "30d"; // 7d|30d|90d|all
    public DateTime Start { get; private set; }
    public DateTime End { get; private set; }

    // KPI
    public int ActiveCustomers { get; set; }
    public int NewCustomers { get; set; }
    public int PointsIn { get; set; }
    public int PointsOut { get; set; }
    public int PpobPending { get; set; }
    public int PpobFail { get; set; }
    public int VoucherGen { get; set; }
    public int VoucherRedeem { get; set; }

    // Chart dataset (label & nilai harian)
    public string LabelsJson { get; set; } = "[]";
    public string PointsInJson { get; set; } = "[]";
    public string PointsOutJson { get; set; } = "[]";

    // Tabel transaksi terbaru
    public List<LatestRow> Latest { get; set; } = new();
    public class LatestRow
    {
        public DateTime Tanggal { get; set; }
        public string Customer { get; set; } = "-";
        public string Ket { get; set; } = "";
        public string Dir { get; set; } = "";
        public int Point { get; set; }
        public string Status { get; set; } = "";
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult d) return d;
        // tentukan periode
        End = DateTime.Today.AddDays(1).AddTicks(-1);
        Start = Period switch
        {
            "7d" => DateTime.Today.AddDays(-6),
            "30d" => DateTime.Today.AddDays(-29),
            "90d" => DateTime.Today.AddDays(-89),
            _ => DateTime.MinValue
        };

        // KPI: Customers
        ActiveCustomers = await _db.Set<M_SOB_CUST>().CountAsync(x => x.ISACTIVE == true);
        if (Start > DateTime.MinValue)
            NewCustomers = await _db.Set<M_SOB_CUST>()
                .CountAsync(x => x.LASTUPDATE >= Start && x.LASTUPDATE <= End);

        // KPI: Points (hist)
        var hist = _db.Set<T_SOB_HIST_TRANSACTION>().AsNoTracking();
        if (Start > DateTime.MinValue) hist = hist.Where(x => x.CREATE_DATE >= Start && x.CREATE_DATE <= End);
        PointsIn = await hist.Where(x => x.DIREC == "+").SumAsync(x => (int?)x.POINT) ?? 0;
        PointsOut = await hist.Where(x => x.DIREC == "-").SumAsync(x => (int?)x.POINT) ?? 0;

        // KPI: PPOB
        PpobPending = await _db.Set<T_SOB_TRANSACTION_OUT>().CountAsync(x => x.STATUS_PPOB == "Pending");
        if (Start > DateTime.MinValue)
            PpobFail = await _db.Set<T_SOB_TRANSACTION_OUT>()
                .CountAsync(x => x.STATUS_PPOB == "Fail" && x.CREATE_DATE >= Start && x.CREATE_DATE <= End);

        // KPI: Voucher (opsional: sesuaikan kolom/tabel kamu)
        if (_db.Model.FindEntityType(typeof(M_SOB_VOUCHER)) is not null)
        {
            var v = _db.Set<M_SOB_VOUCHER>().AsNoTracking();
            if (Start > DateTime.MinValue) v = v.Where(x => x.CREATE_DATE >= Start && x.CREATE_DATE <= End);
            VoucherGen = await v.CountAsync();
            VoucherRedeem = await _db.Set<M_SOB_VOUCHER>()
                .CountAsync(x => x.REDEEM_DATE != null && (Start == DateTime.MinValue || (x.REDEEM_DATE >= Start && x.REDEEM_DATE <= End)));
        }

        // Chart: points in/out per hari (periode)
        if (Start > DateTime.MinValue)
        {
            var days = Enumerable.Range(0, (End.Date - Start.Date).Days + 1)
                                 .Select(i => Start.Date.AddDays(i))
                                 .ToArray();

            var perDayIn = await _db.Set<T_SOB_HIST_TRANSACTION>().AsNoTracking()
                .Where(x => x.DIREC == "+" && x.CREATE_DATE >= Start && x.CREATE_DATE <= End)
                .GroupBy(x => x.CREATE_DATE.Date)
                .Select(g => new { D = g.Key, S = g.Sum(z => z.POINT) })
                .ToDictionaryAsync(x => x.D, x => x.S);

            var perDayOut = await _db.Set<T_SOB_HIST_TRANSACTION>().AsNoTracking()
                .Where(x => x.DIREC == "-" && x.CREATE_DATE >= Start && x.CREATE_DATE <= End)
                .GroupBy(x => x.CREATE_DATE.Date)
                .Select(g => new { D = g.Key, S = g.Sum(z => z.POINT) })
                .ToDictionaryAsync(x => x.D, x => x.S);

            var labels = days.Select(d => d.ToString("dd/MM")).ToArray();
            var valsIn = days.Select(d => perDayIn.TryGetValue(d, out var s) ? s : 0).ToArray();
            var valsOut = days.Select(d => perDayOut.TryGetValue(d, out var s) ? s : 0).ToArray();

            LabelsJson = JsonSerializer.Serialize(labels);
            PointsInJson = JsonSerializer.Serialize(valsIn);
            PointsOutJson = JsonSerializer.Serialize(valsOut);
        }

        // Latest 10 transaksi (union)
        var q1 = _db.Set<T_SOB_HIST_TRANSACTION>().AsNoTracking()
            .Select(x => new { x.CREATE_DATE, x.ID_CUST, Name = (string?)null, Ket = x.SOURCE_, Dir = x.DIREC, Point = x.POINT, Status = "Sukses" });

        var q2 = _db.Set<T_SOB_TRANSACTION_OUT>().AsNoTracking()
            .Select(x => new { CREATE_DATE = x.CREATE_DATE ?? DateTime.MinValue, ID_CUST = x.ID_CUST ?? 0, Name = (string?)null, Ket = x.ITEM_NO, Dir = "-", Point = x.POINT ?? 0, Status = x.STATUS_PPOB ?? "" });

        var latestBase = q1.Concat(q2).OrderByDescending(x => x.CREATE_DATE).Take(10);

        Latest = await (
            from r in latestBase
            join c in _db.Set<M_SOB_CUST>().AsNoTracking()
                on r.ID_CUST equals c.ID_CUST into cj
            from c in cj.DefaultIfEmpty()
            select new LatestRow
            {
                Tanggal = r.CREATE_DATE,
                Customer = string.IsNullOrEmpty(c!.NAMA) ? "-" : c.NAMA!,
                Ket = r.Ket ?? "",
                Dir = r.Dir ?? "",
                Point = r.Point,
                Status = r.Status
            }).ToListAsync();


        return Page();
    }
}

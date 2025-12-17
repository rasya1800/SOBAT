using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Dtos;
using sobat_backend.Helpers;
using sobat_backend.Models;
using System.Text;
using System.Text.Json;



namespace sobat_backend.Pages.Transaction;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    // Filter inputs
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public int? IdCust { get; set; }
    [BindProperty(SupportsGet = true)] public string? Direction { get; set; }   // "+" | "-"
    [BindProperty(SupportsGet = true)] public string? StatusPPOB { get; set; } // "Sukses"|"Pending"|"Fail"
    [BindProperty(SupportsGet = true)] public DateTime? DateFrom { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? DateTo { get; set; }
    [BindProperty(SupportsGet = true)] public int Page { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int PageSize { get; set; } = 50;

    public int Total { get; set; }
    public List<Row> Rows { get; set; } = new();

    public class Row
    {
        public int TransactionId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = "-";
        public string Profesi { get; set; } = "-";
        public string Direction { get; set; } = "";
        public int Poin { get; set; }
        public string Keterangan { get; set; } = "";
        public string StatusPPOB { get; set; } = "";
        public decimal? Nominal { get; set; }
        public string? UserUpdate { get; set; }
        public DateTime Tanggal { get; set; }
        public string? NoHp { get; set; } = "-";

    }

    // builder utama (tanpa paging) → dipakai juga untuk Export
    private IQueryable<Row> BuildQuery()
    {
        // Sumber 1: T_SOB_HIST_TRANSACTION (selalu status "Sukses")
        var q1 = _db.T_SOB_HIST_TRANSACTION.AsNoTracking()
            .Select(x => new Row
            {
                TransactionId = x.ID_,
                CustomerId = x.ID_CUST,
                Poin = x.POINT,
                Keterangan = x.SOURCE_ ?? "",
                Direction = x.DIREC ?? "",
                StatusPPOB = "Sukses",
                Nominal = null,
                UserUpdate = x.CREATE_BY != null ? x.CREATE_BY.ToString() : null,
                Tanggal = x.CREATE_DATE
            });

        // Sumber 2: T_SOB_TRANSACTION_OUT (hanya Pending/Fail), Direction '-'
        var q2 = _db.T_SOB_TRANSACTION_OUT.AsNoTracking()
            .Where(r => r.STATUS_PPOB == "Fail" || r.STATUS_PPOB == "Pending")
            .Select(r => new Row
            {
                TransactionId = r.ID_TRX,
                CustomerId = r.ID_CUST ?? 0,
                Poin = r.POINT ?? 0,
                Keterangan = r.ITEM_NO ?? "",
                Direction = "-",
                StatusPPOB = r.STATUS_PPOB ?? "",
                Nominal = r.NOMINAL_HADIAH,
                UserUpdate = r.CREATE_BY != null ? r.CREATE_BY.ToString() : null,
                Tanggal = r.CREATE_DATE ?? DateTime.MinValue,

            });

        var baseQuery = q1.Concat(q2);

        // Filter awal (sebelum join)
        if (IdCust.HasValue) baseQuery = baseQuery.Where(x => x.CustomerId == IdCust.Value);
     

        if (!string.IsNullOrWhiteSpace(Direction))
            baseQuery = baseQuery.Where(x => x.Direction == Direction);

        if (!string.IsNullOrWhiteSpace(StatusPPOB))
            baseQuery = baseQuery.Where(x => x.StatusPPOB == StatusPPOB);

        if (DateFrom.HasValue)
            baseQuery = baseQuery.Where(x => x.Tanggal >= DateFrom.Value.Date);

        if (DateTo.HasValue)
        {
            var to = DateTo.Value.Date.AddDays(1).AddTicks(-1);
            baseQuery = baseQuery.Where(x => x.Tanggal <= to);
        }

        // LEFT JOIN ke M_SOB_CUST untuk ambil nama (fallback "-")
        var query =
         from r in baseQuery
         join c in _db.M_SOB_CUST.AsNoTracking()
             on r.CustomerId equals c.ID_CUST into custJoin
         from c in custJoin.DefaultIfEmpty()

         join o in _db.M_SOB_CUST_OTP.AsNoTracking()
             on c.ID_CUST_OTP equals o.ID_CUST_OTP into otpJoin
         from o in otpJoin.DefaultIfEmpty()

         select new Row
         {
             TransactionId = r.TransactionId,
             CustomerId = r.CustomerId,
             CustomerName = c != null && c.NAMA != null ? c.NAMA : "-",
             Profesi = c != null && c.PROFESI != null ? c.PROFESI : "-",
             Direction = r.Direction,
             Poin = r.Poin,
             Keterangan = r.Keterangan,
             StatusPPOB = r.StatusPPOB,
             Nominal = r.Nominal,
             UserUpdate = r.UserUpdate,
             Tanggal = r.Tanggal,
             NoHp = o != null && o.NO_HP != null ? o.NO_HP : "-"  // ✅ dari tabel OTP
         };

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim().ToLower();
            baseQuery = baseQuery.Where(x =>
                (x.Keterangan ?? "").ToLower().Contains(term));
        }

        return query.OrderByDescending(x => x.Tanggal).ThenByDescending(x => x.TransactionId);
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        Page = Math.Max(1, Page);
        PageSize = Math.Clamp(PageSize, 1, 200);

        var query = BuildQuery();
        Total = await query.CountAsync();
        Rows = await query.Skip((Page - 1) * PageSize).Take(PageSize).ToListAsync();

        // 🔹 Decrypt nama customer berdasarkan M_SOB_CUST.CONTENT_ENCRYPT
        var custIds = Rows
          .Where(x => x.CustomerId != 0)
          .Select(x => x.CustomerId)
          .Distinct()
          .ToList();

        if (custIds.Any())
        {
            var custDict = await (
                from c in _db.M_SOB_CUST.AsNoTracking()
                join o in _db.M_SOB_CUST_OTP.AsNoTracking()
                    on c.ID_CUST_OTP equals o.ID_CUST_OTP into otpJoin
                from o in otpJoin.DefaultIfEmpty()
                where custIds.Contains(c.ID_CUST)
                select new
                {
                    c.ID_CUST,
                    c.CONTENT_ENCRYPT,
                    NoHp = o.NO_HP
                }
            ).ToDictionaryAsync(x => x.ID_CUST, x => new { x.CONTENT_ENCRYPT, x.NoHp });

            Console.WriteLine($"custDict count: {custDict.Count}"); // ✅ DEBUG

            foreach (var row in Rows)
            {
                if (custDict.TryGetValue(row.CustomerId, out var info))
                {
                    var enc = info.CONTENT_ENCRYPT;
                    var noHp = info.NoHp;

                    if (!string.IsNullOrWhiteSpace(enc))
                    {
                        try
                        {
                            var json = Encryptor.Decrypt(enc);
                            var profile = JsonSerializer.Deserialize<ProfileResponseDto>(json);

                            row.CustomerName = !string.IsNullOrWhiteSpace(profile?.NAMA)
                                ? profile!.NAMA!
                                : "-";

                            row.Profesi = !string.IsNullOrWhiteSpace(profile?.PROFESI)
                                ? profile!.PROFESI!
                                : "-";
                            Console.WriteLine($"Decrypt profesi : {row.Profesi}");

                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Decrypt fail: {ex.Message}");
                            row.CustomerName = "-";
                            row.Profesi = "-";
                        }
                    }

                    row.NoHp = !string.IsNullOrWhiteSpace(noHp) ? noHp : "-";
                }
                else
                {
                    row.CustomerName = "-";
                    row.Profesi = "-";
                    row.NoHp = "-";
                }
            }
        }



        //// 🔹 Filter teks tambahan setelah decrypt
        //if (!string.IsNullOrWhiteSpace(Q))
        //{
        //    var term = Q.Trim().ToLower();
        //    Rows = Rows.Where(r =>
        //        (r.Keterangan.ToLower().Contains(term)) ||
        //        (r.CustomerName.ToLower().Contains(term)) ||
        //        (r.Profesi.ToLower().Contains(term)) ||
        //        (r.StatusPPOB.ToLower().Contains(term))
        //    ).ToList();

        //    Total = Rows.Count;
        //}
        // 🔹 Baru di sini lakukan filter teks (Q)
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim().ToLower();
            Rows = Rows
                .Where(r =>
                    (r.Keterangan.ToLower().Contains(term)) ||
                    (r.Profesi.ToLower().Contains(term)) ||
                    (r.StatusPPOB.ToLower().Contains(term)) ||
                    (r.CustomerName.ToLower().Contains(term)) // ✅ nama hasil decrypt
                )
                .ToList();

            Total = Rows.Count; // update total hasil filter
        }
        return Page();
    }

    // 🔹 Export CSV// 🔹 Export CSV
    public async Task<FileResult> OnGetExportAsync()
    {
        var rows = await BuildQuery().ToListAsync();

        // 🔸 Ambil semua CustomerId unik
        var custIds = rows
            .Where(x => x.CustomerId != 0)
            .Select(x => x.CustomerId)
            .Distinct()
            .ToList();

        if (custIds.Any())
        {
            // 🔸 Gabungkan M_SOB_CUST dan M_SOB_CUST_OTP
            var custDict = await (
                from c in _db.M_SOB_CUST.AsNoTracking()
                join o in _db.M_SOB_CUST_OTP.AsNoTracking()
                    on c.ID_CUST_OTP equals o.ID_CUST_OTP into otpJoin
                from o in otpJoin.DefaultIfEmpty()
                where custIds.Contains(c.ID_CUST)
                select new
                {
                    c.ID_CUST,
                    c.CONTENT_ENCRYPT,
                    NoHp = o.NO_HP
                }
            ).ToDictionaryAsync(x => x.ID_CUST, x => new
            {
                x.CONTENT_ENCRYPT,
                x.NoHp
            });

            // 🔸 Decrypt nama dan isi data
            foreach (var r in rows)
            {
                if (custDict.TryGetValue(r.CustomerId, out var info))
                {
                    var enc = info.CONTENT_ENCRYPT;
                    var noHp = info.NoHp;

                    if (!string.IsNullOrWhiteSpace(enc))
                    {
                        try
                        {
                            var json = Encryptor.Decrypt(enc);
                            var profile = JsonSerializer.Deserialize<ProfileResponseDto>(json);
                            if (!string.IsNullOrWhiteSpace(profile?.NAMA))
                                r.CustomerName = profile.NAMA!;
                            if (!string.IsNullOrWhiteSpace(profile?.PROFESI))
                                r.Profesi = profile.PROFESI!;
                        }
                        catch
                        {
                            r.CustomerName = "-";
                            r.Profesi = "-";
                        }
                    }

                    // Tambahkan No HP dari OTP
                    r.NoHp = !string.IsNullOrWhiteSpace(noHp) ? noHp : "-";
                }
                else
                {
                    r.CustomerName = "-";
                    r.Profesi = "-";
                    r.NoHp = "-";
                }
            }
        }

        // 🔸 Fungsi escapte CSV
        string Esc(string? s) => s == null ? "" : "\"" + s.Replace("\"", "\"\"") + "\"";

        // 🔸 Build CSV header
        var sb = new StringBuilder();
        sb.AppendLine("TransactionID,CustomerID,CustomerName,Profesi,NoHp,Direction,Points,Keterangan,StatusPPOB,Nominal,UserUpdate,LastUpdate");

        // 🔸 Build data rows
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                r.TransactionId,
                r.CustomerId,
                Esc(r.CustomerName),
                Esc(r.Profesi),
                Esc(r.NoHp),
                Esc(r.Direction),
                r.Poin,
                Esc(r.Keterangan),
                Esc(r.StatusPPOB),
                r.Nominal?.ToString() ?? "",
                Esc(r.UserUpdate),
                r.Tanggal.ToString("yyyy-MM-dd HH:mm:ss")
            ));
        }

        // 🔸 Return file
        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        var fname = $"trx_point_{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
        return File(bytes, "text/csv", fname);
    }

}

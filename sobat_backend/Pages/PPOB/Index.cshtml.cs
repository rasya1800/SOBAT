using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities; // untuk QueryHelpers
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Dtos;
using sobat_backend.Helpers;
using sobat_backend.Models;
using sobat_backend.Services;
using System.Text.Json;

namespace sobat_backend.Pages.PPOB;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IHttpClientFactory _http;
    private readonly IConfiguration _cfg;
    private readonly FcmService _fcm;

    public IndexModel(AppDbContext db, IHttpClientFactory http, IConfiguration cfg, FcmService fcm)
    {
        _db = db;
        _http = http;
        _cfg = cfg;
        _fcm = fcm;
    }

    // search & filters
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; } // "Pending" | "Success" | "Fail" | null
    [BindProperty(SupportsGet = true)] public DateTime? DateFrom { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? DateTo { get; set; }

    // paging
    [BindProperty(SupportsGet = true)] public int Page { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int PageSize { get; set; } = 50;

    public int Total { get; set; }
    public List<Row> Rows { get; set; } = new();

    public class Row
    {
        public int TrxId { get; set; }
        public string DocNo { get; set; } = "-";
        public DateTime? Tanggal { get; set; }
        public string CustomerName { get; set; } = "-";
        public int? CustomerId { get; set; }

        public int Point { get; set; }
        public string? Hadiah { get; set; }
        public string Status { get; set; } = "";
        public string UserUpdate { get; set; } = "-";
        public DateTime? LastUpdate { get; set; }   // waktu terakhir status diset
    }

    //public async Task<IActionResult> OnGetAsync()
    //{
    //    if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

    //    Page = Math.Max(1, Page);
    //    PageSize = Math.Clamp(PageSize, 1, 200);

    //    var baseQuery = _db.T_SOB_TRANSACTION_OUT.AsNoTracking()
    //      .Where(t => t.DOC_NO != null && t.DOC_NO != "");

    //    // filter teks
    //    if (!string.IsNullOrWhiteSpace(Q))
    //    {
    //        var term = Q.Trim().ToLower();
    //        baseQuery = baseQuery.Where(t =>
    //            (t.ID_TRX.ToString().Contains(term)) ||
    //            ((t.HADIAH ?? "").ToLower().Contains(term)) ||
    //            ((t.STATUS_PPOB ?? "").ToLower().Contains(term)));
    //    }

    //    // filter status
    //    if (!string.IsNullOrWhiteSpace(Status))
    //        baseQuery = baseQuery.Where(t => (t.STATUS_PPOB ?? "") == Status);

    //    // filter tanggal (pakai kolom request time)
    //    if (DateFrom.HasValue)
    //    {
    //        var from = DateFrom.Value.Date;
    //        baseQuery = baseQuery.Where(t => t.CREATE_DATE >= from);
    //    }
    //    if (DateTo.HasValue)
    //    {
    //        var to = DateTo.Value.Date.AddDays(1); // exclusive
    //        baseQuery = baseQuery.Where(t => t.CREATE_DATE < to);
    //    }

    //    // join (left) untuk nama customer & user
    //    var query =
    //        from t in baseQuery
    //        join c in _db.Set<M_SOB_CUST>().AsNoTracking()
    //            on t.ID_CUST equals (int?)c.ID_CUST into custJoin
    //        from c in custJoin.DefaultIfEmpty()
    //        join u in _db.Set<M_SOB_APPUSER>().AsNoTracking()
    //            on t.UPDATE_BY equals (int?)u.APPUSER_ID into userJoin // gunakan UPDATE_BY
    //        from u in userJoin.DefaultIfEmpty()
    //        select new Row
    //        {
    //            TrxId = t.ID_TRX,
    //            DocNo = t.DOC_NO,
    //            Tanggal = t.CREATE_DATE,
    //            CustomerName = string.IsNullOrWhiteSpace(c!.NAMA) ? "-" : c.NAMA,
    //            CustomerId = t.ID_CUST,
    //            Point = t.POINT ?? 0,
    //            Hadiah = t.HADIAH,
    //            Status = t.STATUS_PPOB ?? "",
    //            UserUpdate = !string.IsNullOrWhiteSpace(u!.NAMA) ? u.NAMA! : "-",
    //            LastUpdate =  t.UPDATE_DATE
    //        };

    //    query = query.OrderByDescending(x => x.Tanggal).ThenByDescending(x => x.TrxId);

    //    Total = await query.CountAsync();
    //    var totalPages = Math.Max(1, (int)Math.Ceiling((double)Total / PageSize));
    //    Page = Math.Clamp(Page, 1, totalPages);

    //    Rows = await query.Skip((Page - 1) * PageSize).Take(PageSize).ToListAsync();

    //    return Page();
    //}
    public async Task<IActionResult> OnGetAsync()
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        Page = Math.Max(1, Page);
        PageSize = Math.Clamp(PageSize, 1, 200);

        var baseQuery = _db.T_SOB_TRANSACTION_OUT.AsNoTracking()
            .Where(t => t.DOC_NO != null && t.DOC_NO != "");

        // 🔹 Filter status
        if (!string.IsNullOrWhiteSpace(Status))
            baseQuery = baseQuery.Where(t => (t.STATUS_PPOB ?? "") == Status);

        // 🔹 Filter tanggal
        if (DateFrom.HasValue)
        {
            var from = DateFrom.Value.Date;
            baseQuery = baseQuery.Where(t => t.CREATE_DATE >= from);
        }
        if (DateTo.HasValue)
        {
            var to = DateTo.Value.Date.AddDays(1);
            baseQuery = baseQuery.Where(t => t.CREATE_DATE < to);
        }

        // 🔹 Join user, cust (tapi nama nanti di-decrypt)
        var query =
            from t in baseQuery
            join c in _db.M_SOB_CUST.AsNoTracking()
                on t.ID_CUST equals (int?)c.ID_CUST into custJoin
            from c in custJoin.DefaultIfEmpty()
            join u in _db.M_SOB_APPUSER.AsNoTracking()
                on t.UPDATE_BY equals (int?)u.APPUSER_ID into userJoin
            from u in userJoin.DefaultIfEmpty()
            select new Row
            {
                TrxId = t.ID_TRX,
                DocNo = t.DOC_NO,
                Tanggal = t.CREATE_DATE,
                CustomerName = "-", // nanti diisi hasil decrypt
                CustomerId = t.ID_CUST,
                Point = t.POINT ?? 0,
                Hadiah = t.HADIAH,
                Status = t.STATUS_PPOB ?? "",
                UserUpdate = !string.IsNullOrWhiteSpace(u!.NAMA) ? u.NAMA! : "-",
                LastUpdate = t.UPDATE_DATE
            };

        query = query.OrderByDescending(x => x.Tanggal).ThenByDescending(x => x.TrxId);

        Total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling((double)Total / PageSize));
        Page = Math.Clamp(Page, 1, totalPages);

        Rows = await query.Skip((Page - 1) * PageSize).Take(PageSize).ToListAsync();

        // 🔹 Decrypt nama customer
        var custIds = Rows.Where(r => r.CustomerId.HasValue).Select(r => r.CustomerId!.Value).Distinct().ToList();

        if (custIds.Any())
        {
            var custDict = await _db.M_SOB_CUST
                .AsNoTracking()
                .Where(c => custIds.Contains(c.ID_CUST))
                .Select(c => new { c.ID_CUST, c.CONTENT_ENCRYPT })
                .ToDictionaryAsync(x => x.ID_CUST, x => x.CONTENT_ENCRYPT);

            foreach (var row in Rows)
            {
                if (row.CustomerId.HasValue && custDict.TryGetValue(row.CustomerId.Value, out var enc) && !string.IsNullOrWhiteSpace(enc))
                {
                    try
                    {
                        var json = Encryptor.Decrypt(enc);
                        var profile = JsonSerializer.Deserialize<ProfileResponseDto>(json);
                        if (!string.IsNullOrWhiteSpace(profile?.NAMA))
                            row.CustomerName = profile.NAMA!;
                    }
                    catch
                    {
                        row.CustomerName = "-";
                    }
                }
            }
        }

        // 🔹 Baru di sini lakukan filter teks (Q)
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim().ToLower();
            Rows = Rows
                .Where(r =>
                    (r.DocNo.ToLower().Contains(term)) ||
                    (r.Hadiah?.ToLower().Contains(term) ?? false) ||
                    (r.Status.ToLower().Contains(term)) ||
                    (r.CustomerName.ToLower().Contains(term)) // ✅ nama hasil decrypt
                )
                .ToList();

            Total = Rows.Count; // update total hasil filter
        }

        return Page();
    }


    //[BindProperty]
    //public string? ApiStatusMessage { get; set; }
    //public async Task<JsonResult> OnGetCheckStatusAsync(string docNo)
    //{
    //    if (string.IsNullOrWhiteSpace(docNo))
    //        return new JsonResult(new { success = false, message = "DocNo kosong." });

    //    // 🔹 Ambil data transaksi + nama customer
    //    var trx = await (
    //        from t in _db.T_SOB_TRANSACTION_OUT
    //        join c in _db.M_SOB_CUST on t.ID_CUST equals c.ID_CUST into custJoin
    //        from c in custJoin.DefaultIfEmpty()
    //        where t.DOC_NO == docNo
    //        select new
    //        {
    //            t.ID_TRX,
    //            t.ID_CUST,
    //            t.DOC_NO,
    //            t.ID_POINT,
    //            t.NO_HP_HADIAH,
    //            CustName = c.NAMA
    //        }
    //    ).FirstOrDefaultAsync();

    //    if (trx == null)
    //        return new JsonResult(new { success = false, message = "Transaksi tidak ditemukan." });

    //    var productCode = await _db.VW_M_SOB_POINT_ACTIVE
    //        .Where(v => v.ID_ == trx.ID_POINT && v.CEK_TERPAKAI == "Active")
    //        .Select(v => v.CODE_)
    //        .FirstOrDefaultAsync();

    //    var custName = trx.CustName ?? "-";
    //    var nomor = trx.NO_HP_HADIAH ?? "-";

    //    // 🔹 Panggil API eksternal
    //    var baseUrl = $"{Request.Scheme}://{Request.Host}/api/Points/check_status_ayoconnect";
    //    var qs = new Dictionary<string, string?>
    //    {
    //        ["id_trxn"] = docNo,
    //        ["nama"] = custName,
    //        ["nomor"] = nomor,
    //        ["product"] = productCode ?? string.Empty
    //    };
    //    var url = QueryHelpers.AddQueryString(baseUrl, qs);

    //    var client = _http.CreateClient();
    //    client.Timeout = TimeSpan.FromSeconds(30);
    //    var resp = await client.GetAsync(url);
    //    var text = await resp.Content.ReadAsStringAsync();


    //    // 🔹 Ambil hasil dari JSON
    //    string? messageId = null;
    //    bool? isSuccess = null;

    //    try
    //    {
    //        using var doc = JsonDocument.Parse(text);
    //        var root = doc.RootElement;

    //        if (root.TryGetProperty("success", out var sEl))
    //        {
    //            isSuccess = sEl.ValueKind == JsonValueKind.True ||
    //                        (sEl.ValueKind == JsonValueKind.String &&
    //                         bool.TryParse(sEl.GetString(), out var b) && b);
    //        }

    //        if (root.TryGetProperty("message", out var msgEl))
    //        {
    //            if (msgEl.TryGetProperty("ID", out var idMsg))
    //                messageId = idMsg.GetString();
    //        }
    //    }
    //    catch
    //    {
    //        messageId = "Format respons tidak valid.";
    //    }

    //    // 🔹 Update status PPOB di DB
    //    if (isSuccess == true)
    //    {
    //        await _db.Database.ExecuteSqlRawAsync(@"
    //        UPDATE dbo.T_SOB_TRANSACTION_OUT
    //        SET STATUS_PPOB = 'Sukses', UPDATE_DATE = GETDATE()
    //        WHERE DOC_NO = {0}", docNo);
    //    }
    //    else if (isSuccess == false)
    //    {
    //        await _db.Database.ExecuteSqlRawAsync(@"
    //        UPDATE dbo.T_SOB_TRANSACTION_OUT
    //        SET STATUS_PPOB = 'Fail', UPDATE_DATE = GETDATE()
    //        WHERE DOC_NO = {0}", docNo);
    //    }

    //    // 🔹 Kirim notifikasi FCM
    //    try
    //    {
    //        var tokens = await _db.M_SOB_DEVICE_TOKEN
    //            .Where(t => t.ID_CUST == trx.ID_CUST && !string.IsNullOrEmpty(t.DEVICE_TOKEN))
    //            .Select(t => t.DEVICE_TOKEN)
    //            .ToListAsync();

    //        if (tokens.Any())
    //        {
    //            string title, body;

    //            if (isSuccess == true)
    //            {
    //                title = "Redeem Berhasil 🎉";
    //                body = messageId ?? "Transaksi Anda telah berhasil.";
    //            }
    //            else
    //            {
    //                title = "Redeem Gagal ❌";
    //                body = messageId ?? "Transaksi gagal diproses.";
    //            }

    //            foreach (var token in tokens)
    //            {
    //                var ok = await _fcm.SendAsync(token, title, body, new
    //                {
    //                    page = "poinhistory",
    //                    doc_no = docNo
    //                });
    //                Console.WriteLine($"[FCM] Kirim ke {trx.ID_CUST}: {ok}");
    //            }
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        Console.WriteLine($"[FCM] Gagal kirim notifikasi: {ex.Message}");
    //    }

    //    // 🔹 Kembalikan hasil
    //    return new JsonResult(new
    //    {
    //        success = resp.IsSuccessStatusCode,
    //        docNo,
    //        message = messageId ?? (isSuccess == true ? "Transaksi berhasil" : "Transaksi gagal"),
    //        isSuccess
    //    });
    //}

    [BindProperty]
    public string? ApiStatusMessage { get; set; }

    public async Task<JsonResult> OnGetCheckStatusAsync(string docNo)
    {
        if (string.IsNullOrWhiteSpace(docNo))
            return new JsonResult(new { success = false, message = "DocNo kosong." });

        // 🔹 Ambil data transaksi + encrypted content customer
        var trx = await (
            from t in _db.T_SOB_TRANSACTION_OUT
            join c in _db.M_SOB_CUST on t.ID_CUST equals c.ID_CUST into custJoin
            from c in custJoin.DefaultIfEmpty()
            where t.DOC_NO == docNo
            select new
            {
                t.ID_TRX,
                t.ID_CUST,
                t.DOC_NO,
                t.ID_POINT,
                t.NO_HP_HADIAH,
                c.CONTENT_ENCRYPT
            }
        ).FirstOrDefaultAsync();

        if (trx == null)
            return new JsonResult(new { success = false, message = "Transaksi tidak ditemukan." });

        // 🔹 Decrypt nama customer dari CONTENT_ENCRYPT
        string custName = "-";
        if (!string.IsNullOrWhiteSpace(trx.CONTENT_ENCRYPT))
        {
            try
            {
                var json = Encryptor.Decrypt(trx.CONTENT_ENCRYPT);
                var profile = JsonSerializer.Deserialize<ProfileResponseDto>(json);
                if (!string.IsNullOrWhiteSpace(profile?.NAMA))
                    custName = profile.NAMA!;
            }
            catch
            {
                custName = "-"; // fallback jika decrypt gagal
            }
        }

        var nomor = trx.NO_HP_HADIAH ?? "-";

        // 🔹 Ambil kode produk aktif
        var productCode = await _db.VW_M_SOB_POINT_ACTIVE
            .Where(v => v.ID_ == trx.ID_POINT && v.CEK_TERPAKAI == "Active")
            .Select(v => v.CODE_)
            .FirstOrDefaultAsync();

        // 🔹 Panggil API eksternal
        var baseUrl = $"{Request.Scheme}://{Request.Host}/api/Points/check_status_ayoconnect";
        var qs = new Dictionary<string, string?>
        {
            ["id_trxn"] = docNo,
            ["nama"] = custName,
            ["nomor"] = nomor,
            ["product"] = productCode ?? string.Empty
        };
        var url = QueryHelpers.AddQueryString(baseUrl, qs);

        var client = _http.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(30);
        var resp = await client.GetAsync(url);
        var text = await resp.Content.ReadAsStringAsync();

        // 🔹 Ambil hasil dari JSON
        string? messageId = null;
        bool? isSuccess = null;
        try
        {
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;

            // ✅ success bisa boolean atau string
            if (root.TryGetProperty("success", out var sEl))
            {
                isSuccess = sEl.ValueKind == JsonValueKind.True ||
                            (sEl.ValueKind == JsonValueKind.String &&
                             bool.TryParse(sEl.GetString(), out var b) && b);
            }

            // ✅ message adalah string biasa (bukan objek)
            if (root.TryGetProperty("message", out var msgEl))
            {
                if (msgEl.ValueKind == JsonValueKind.String)
                    messageId = msgEl.GetString();
            }

            // ✅ ambil data.customerName kalau mau tampilkan nama tambahan
            if (root.TryGetProperty("data", out var dataEl))
            {
                if (dataEl.TryGetProperty("customerName", out var custEl) &&
                    custEl.ValueKind == JsonValueKind.String)
                {
                    var custNameApi = custEl.GetString();
                    if (!string.IsNullOrEmpty(custNameApi))
                        messageId += $" | {custNameApi}";
                }
            }
        }
        catch (Exception ex)
        {
            messageId = $"Format respons tidak valid: {ex.Message}";
        }

        // 🔹 Update status PPOB di DB
        if (isSuccess == true)
        {
            await _db.Database.ExecuteSqlRawAsync(@"
        UPDATE dbo.T_SOB_TRANSACTION_OUT
        SET STATUS_PPOB = 'Sukses', UPDATE_DATE = GETDATE()
        WHERE DOC_NO = {0}", docNo);
        }
        else if (isSuccess == false)
        {
            await _db.Database.ExecuteSqlRawAsync(@"
        UPDATE dbo.T_SOB_TRANSACTION_OUT
        SET STATUS_PPOB = 'Fail', UPDATE_DATE = GETDATE()
        WHERE DOC_NO = {0}", docNo);
        }

        // 🔹 Kirim notifikasi FCM
        try
        {
            var tokens = await _db.M_SOB_DEVICE_TOKEN
                .Where(t => t.ID_CUST == trx.ID_CUST && !string.IsNullOrEmpty(t.DEVICE_TOKEN))
                .Select(t => t.DEVICE_TOKEN)
                .ToListAsync();

            if (tokens.Any())
            {
                string title, body;

                if (isSuccess == true)
                {
                    title = "Redeem Berhasil 🎉";
                    body = messageId ?? "Transaksi Anda telah berhasil.";
                }
                else
                {
                    title = "Redeem Gagal ❌";
                    body = messageId ?? "Transaksi gagal diproses.";
                }

                foreach (var token in tokens)
                {
                    var ok = await _fcm.SendAsync(token, title, body, new
                    {
                        page = "poinhistory",
                        doc_no = docNo
                    });
                    Console.WriteLine($"[FCM] Kirim ke {trx.ID_CUST}: {ok}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[FCM] Gagal kirim notifikasi: {ex.Message}");
        }

        // 🔹 Kembalikan hasil
        return new JsonResult(new
        {
            success = resp.IsSuccessStatusCode,
            docNo,
            custName,
            message = messageId ?? (isSuccess == true ? "Transaksi berhasil" : "Transaksi gagal"),
            isSuccess
        });
    }


    // Tandai Fail (POST) + catat waktu & user + kirim notifikasi
    public async Task<IActionResult> OnPostFailAsync([FromForm] int[]? selectedIds,
                                                     [FromForm] int page,
                                                     [FromForm] int pageSize)
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        if (selectedIds == null || selectedIds.Length == 0)
        {
            TempData["Message"] = "Tidak ada baris yang dipilih.";
            return RedirectToPage("./Index", new { Page = page, PageSize = pageSize, Status = Status, DateFrom, DateTo });
        }

        var userId = HttpContext.Session.GetInt32("appuseR_ID") ?? 0;
        var now = DateTime.Now;

        // ambil data transaksi terkait untuk notifikasi
        var trxList = await _db.T_SOB_TRANSACTION_OUT
            .Where(t => selectedIds.Contains(t.ID_TRX))
            .Select(t => new { t.ID_TRX, t.ID_CUST, t.DOC_NO })
            .ToListAsync();

        // update status
        var ps = selectedIds.Select((id, i) => new SqlParameter($"@p{i}", id)).ToArray();
        var inClause = string.Join(",", ps.Select(p => p.ParameterName));

        var sql = $@"
UPDATE dbo.T_SOB_TRANSACTION_OUT
SET STATUS_PPOB = 'Fail',
    UPDATE_BY   = @userId,
    UPDATE_DATE = @now
WHERE STATUS_PPOB = 'Pending'
  AND ID_TRX IN ({inClause});";

        var allParams = ps.Concat(new[]
        {
        new SqlParameter("@userId", userId),
        new SqlParameter("@now", now)
    }).ToArray();

        var affected = await _db.Database.ExecuteSqlRawAsync(sql, allParams);

        // kirim notifikasi FCM
        try
        {
            foreach (var trx in trxList)
            {
                var tokens = await _db.M_SOB_DEVICE_TOKEN
                    .Where(t => t.ID_CUST == trx.ID_CUST && !string.IsNullOrEmpty(t.DEVICE_TOKEN))
                    .Select(t => t.DEVICE_TOKEN)
                    .ToListAsync();

                foreach (var token in tokens)
                {
                    await _fcm.SendAsync(
                        token,
                        "Redeem Gagal ❌",
                        $"Transaksi {trx.DOC_NO} telah ditandai gagal oleh admin.",
                        new { page = "poinhistory", doc_no = trx.DOC_NO });
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[FCM] Gagal kirim notifikasi Fail: {ex.Message}");
        }

        TempData["Message"] = $"Berhasil menandai {affected} transaksi menjadi Fail.";
        return RedirectToPage("./Index", new { Page = page, PageSize = pageSize, Status = Status, DateFrom, DateTo });
    }

    // Tandai Success (POST) + catat waktu & user + kirim notifikasi
    public async Task<IActionResult> OnPostSuccessAsync([FromForm] int[]? selectedIds,
                                                        [FromForm] int page,
                                                        [FromForm] int pageSize)
    {
        if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

        if (selectedIds == null || selectedIds.Length == 0)
        {
            TempData["Message"] = "Tidak ada baris yang dipilih.";
            return RedirectToPage("./Index", new { Page = page, PageSize = pageSize, Status = Status, DateFrom, DateTo });
        }

        var userId = HttpContext.Session.GetInt32("appuseR_ID") ?? 0;
        var now = DateTime.Now;

        // ambil data transaksi terkait untuk notifikasi
        var trxList = await _db.T_SOB_TRANSACTION_OUT
            .Where(t => selectedIds.Contains(t.ID_TRX))
            .Select(t => new { t.ID_TRX, t.ID_CUST, t.DOC_NO })
            .ToListAsync();

        var ps = selectedIds.Select((id, i) => new SqlParameter($"@p{i}", id)).ToArray();
        var inClause = string.Join(",", ps.Select(p => p.ParameterName));

        var sql = $@"
        UPDATE dbo.T_SOB_TRANSACTION_OUT
        SET STATUS_PPOB = 'Sukses',
            UPDATE_BY   = @userId,
            UPDATE_DATE = @now
        WHERE STATUS_PPOB = 'Pending'
          AND ID_TRX IN ({inClause});";

        var allParams = ps.Concat(new[]
        {
        new SqlParameter("@userId", userId),
        new SqlParameter("@now", now)
    }).ToArray();

        var affected = await _db.Database.ExecuteSqlRawAsync(sql, allParams);

        // kirim notifikasi FCM
        try
        {
            foreach (var trx in trxList)
            {
                var tokens = await _db.M_SOB_DEVICE_TOKEN
                    .Where(t => t.ID_CUST == trx.ID_CUST && !string.IsNullOrEmpty(t.DEVICE_TOKEN))
                    .Select(t => t.DEVICE_TOKEN)
                    .ToListAsync();

                foreach (var token in tokens)
                {
                    await _fcm.SendAsync(
                        token,
                        "Redeem Berhasil 🎉",
                        $"Transaksi {trx.DOC_NO} telah disetujui dan berhasil diproses.",
                        new { page = "poinhistory", doc_no = trx.DOC_NO });
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[FCM] Gagal kirim notifikasi Success: {ex.Message}");
        }

        TempData["Message"] = $"Berhasil menandai {affected} transaksi menjadi Success.";
        return RedirectToPage("./Index", new { Page = page, PageSize = pageSize, Status = Status, DateFrom, DateTo });
    }


}

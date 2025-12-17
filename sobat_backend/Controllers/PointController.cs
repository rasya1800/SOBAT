using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities; // QueryHelpers
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.IdentityModel.Tokens; // Base64UrlEncoder
using Newtonsoft.Json;
using sobat_backend.Data;
using sobat_backend.Helpers;
using sobat_backend.Models;
using sobat_backend.Services;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using static sobat_backend.Controllers.PointsController;

namespace sobat_backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // wajib Bearer token
    public class PointsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly LocalDbContext _localDb; // tambahkan field baru
        private readonly FcmService _fcm;
        private readonly IHttpClientFactory _httpFactory;
        private readonly IConfiguration _cfg;
        private readonly AyoConnectService _ayoService;
        private readonly MailService _mail;
        public PointsController(
            AppDbContext db,
            IHttpClientFactory httpFactory,
            IConfiguration cfg,
            FcmService fcm,
            LocalDbContext localDb,
            AyoConnectService ayoService, MailService mail)
        {
            _db = db;
            _httpFactory = httpFactory;
            _cfg = cfg;
            _fcm = fcm;
            _localDb = localDb;
            _ayoService = ayoService; // ✅ injeksi service
            _mail = mail;
        }

        public record PointDto(int CustomerId, string? Nama, int Point); 
         public record PagedResult<T>(int total, int page, int pageSize, IReadOnlyList<T> items);
        // ====== DTO untuk produk Ayopop ======
        public record PoinProductDto(
    string name,
    string code,
    string? biller,
    string? category,
    decimal amount,
    bool active,
    string? type,
    string? logo
);

        public record RedeemPointDto(int CustomerId,  int IdPoint, string Hp, int Username);

        public sealed class PoinProductDtosync
         {
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("code")] public string Code { get; set; } = "";
        [JsonPropertyName("biller")] public string Biller { get; set; } = "";
        [JsonPropertyName("category")] public string Category { get; set; } = "";
        [JsonPropertyName("amount")] public decimal Amount { get; set; }   // aman untuk 1.000.000++
        [JsonPropertyName("adminFee")][JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] public string AdminFee { get; set; } // di JSON = angka (0)
        [JsonPropertyName("active")] public bool Active { get; set; }
        [JsonPropertyName("type")] public string Type { get; set; } = "";
        [JsonPropertyName("logo")] public string Logo { get; set; } = "";
}

        private static string CreateAyopopJwt(string partnerId, string secret)
        {
            var headerJson = "{\"alg\":\"HS256\",\"typ\":\"JWT\"}";

            // ✅ Gunakan namespace eksplisit untuk mencegah bentrok
            var payloadObj = new { partnerId, iat = DateTimeOffset.UtcNow.ToUnixTimeSeconds() };
            var payloadJson = System.Text.Json.JsonSerializer.Serialize(payloadObj);

            var hB64 = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(headerJson));
            var pB64 = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(payloadJson));
            var unsigned = $"{hB64}.{pB64}";

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var sig = hmac.ComputeHash(Encoding.UTF8.GetBytes(unsigned));
            var sB64 = Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(sig);

            return $"{unsigned}.{sB64}";
        }

        // POST: /api/Points/poin_product
        // Body (opsional) akan diteruskan apa adanya ke Ayopop.[HttpPost("poin_product")]
        [HttpPost("poin_product")]
        [AllowAnonymous] // supaya bisa dipanggil saat access token expired
        public async Task<IActionResult> PoinProductActive()
        {
            try
            {
                var list = await _db.VW_M_SOB_POINT_ACTIVE
                    .AsNoTracking()
                    .Where(p => p.CEK_TERPAKAI == "Active") // ✅ filter di sini
                    .Select(p => new
                    {
                        id = p.ID_,
                        name = !string.IsNullOrEmpty(p.HADIAH) ? p.HADIAH : (p.TYPE_ + " " + (p.CODE_ ?? "")),
                        description = (string)null,
                        code = p.CODE_,
                        logo = (string)null,
                        amount = p.DISPLAY_POINT,   // ✅ sekarang int, cocok dengan Flutter
                        display_point = p.DISPLAY_POINT,   // ✅ sekarang int, cocok dengan Flutter
                        cost = p.POINT,
                        biller = p.TYPE_,
                        category = p.TYPE_,
                        active = true,
                        type = p.TYPE_,
                        userupdate = p.USERUPDATE,
                        lastupdate = p.LASTUPDATE
                    }).ToListAsync();

                return Ok(new
                {
                    success = true,
                    count = list.Count,
                    data = list
                });
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = $"Gagal load produk: {ex.Message}" });
            }
        }

        //[HttpPost("sync_product")]
        //[AllowAnonymous]
        //public async Task<IActionResult> SyncProduct()
        //{
        //    // Ambil produk dari Ayopop API (panggil internal method)
        //    var partnerId = _cfg["Ayopop:PartnerId"];
        //    var secret = _cfg["Ayopop:Secret"];
        //    var apiKey = _cfg["Ayopop:ApiKey"];
        //    var token = CreateAyopopJwt(partnerId, secret);

        //    var client = _httpFactory.CreateClient();
        //    var req = new HttpRequestMessage(HttpMethod.Post, "https://pipe.ayopop.id/api/v2/partner/products");
        //    req.Headers.TryAddWithoutValidation("KEY", apiKey);
        //    req.Headers.TryAddWithoutValidation("TOKEN", token);
        //    req.Headers.TryAddWithoutValidation("VERSION", "2.0");
        //    req.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        //    var resp = await client.SendAsync(req);
        //    if (!resp.IsSuccessStatusCode)
        //        return Ok(new { success = false, message = "Gagal ambil produk dari Ayopop" });

        //    var json = await resp.Content.ReadAsStringAsync();

        //    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        //    var payload = JsonSerializer.Deserialize<AyopopProductResponse>(json, options);

        //    if (payload is null || payload.Data is null)
        //        return Ok(new { success = false, message = "Struktur JSON tidak sesuai atau data null." });

        //    var arr = payload.Data;

        //    if (arr == null) return Ok(new { success = false, message = "Produk kosong" });

        //    // hanya ambil yg active=true
        //    var activeProducts = arr.Where(x => x.active).ToList();

        //    using var trx = await _db.Database.BeginTransactionAsync();
        //    foreach (var p in activeProducts)
        //    {
        //        var existing = await _db.M_SOB_POINT_API.FirstOrDefaultAsync(x => x.CODE == p.code);
        //        if (existing != null)
        //        {
        //            existing.NAME = p.name;
        //            existing.DESCRIPTION = "";
        //            existing.LOGO = p.logo ?? "";
        //            existing.AMOUNT = p.amount;
        //            existing.ADMINFEE = "0";
        //            existing.BILLER = p.biller ?? "";
        //            existing.CATEGORY = p.category ?? "";
        //            existing.ACTIVE = p.active;
        //            existing.TYPE_ = p.type ?? "";
        //            existing.USERUPDATE = 0;
        //            existing.LASTUPDATE = DateTime.Now;
        //        }
        //        else
        //        {
        //            _db.M_SOB_POINT_API.Add(new M_SOB_POINT_API
        //            {
        //                NAME = p.name,
        //                DESCRIPTION = "",
        //                CODE = p.code,
        //                LOGO = p.logo ?? "",
        //                AMOUNT = p.amount,
        //                ADMINFEE = "0",
        //                BILLER = p.biller ?? "",
        //                CATEGORY = p.category ?? "",
        //                ACTIVE = p.active,
        //                TYPE_ = p.type ?? "",
        //                USERUPDATE = 0,
        //                LASTUPDATE = DateTime.Now
        //            });
        //        }
        //    }
        //    await _db.SaveChangesAsync();
        //    await trx.CommitAsync();

        //    return Ok(new { success = true, message = $"{activeProducts.Count} produk tersimpan" });
        //}
        [HttpPost("sync_product")]
        [AllowAnonymous]
        public async Task<IActionResult> SyncProduct()
        {
            try
            {
                var cfg = await _db.AyoConnect_Konfigurasi.AsNoTracking().FirstOrDefaultAsync();
                if (cfg == null)
                    return Ok(new { success = false, message = "Konfigurasi AyoConnect tidak ditemukan di DB." });

                // 🔹 Buat token JWT (benar)
                var token = CreateAyopopJwt(cfg.api_key, cfg.api_secret);

                // 🔹 Gunakan endpoint daftar produk (Ayopop/AyoConnect)
                var client = _httpFactory.CreateClient();
                var req = new HttpRequestMessage(HttpMethod.Post, "https://pipe.ayopop.id/api/v2/partner/products");
                req.Headers.TryAddWithoutValidation("KEY", cfg.api_key);
                req.Headers.TryAddWithoutValidation("VERSION", "2.0");
                req.Headers.TryAddWithoutValidation("TOKEN", token);
                req.Content = new StringContent("{}", Encoding.UTF8, "application/json");

                var resp = await client.SendAsync(req);
                var json = await resp.Content.ReadAsStringAsync();

                if (!resp.IsSuccessStatusCode)
                    return Ok(new { success = false, message = "Gagal ambil produk dari AyoConnect", raw = json });

                // ✅ Deserialize dengan class yang benar
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var payload = System.Text.Json.JsonSerializer.Deserialize<AyopopProductResponse>(json, options);

                if (payload is null || payload.Data is null)
                    return Ok(new { success = false, message = "Struktur JSON tidak sesuai atau data null." });


                // 🔹 Jika data berupa array, konversi langsung
                // hanya ambil yg active=true

                var arr = payload.Data;

                var activeProducts = arr.Where(x => x.active).ToList();

                using var trx = await _db.Database.BeginTransactionAsync();
                foreach (var p in activeProducts)
                {
                    var existing = await _db.M_SOB_POINT_API.FirstOrDefaultAsync(x => x.CODE == p.code);
                    if (existing != null)
                    {
                        existing.NAME = p.name;
                        existing.DESCRIPTION = "";
                        existing.LOGO = p.logo ?? "";
                        existing.AMOUNT = p.amount;
                        existing.ADMINFEE = "0";
                        existing.BILLER = p.biller ?? "";
                        existing.CATEGORY = p.category ?? "";
                        existing.ACTIVE = p.active;
                        existing.TYPE_ = p.type ?? "";
                        existing.USERUPDATE = 0;
                        existing.LASTUPDATE = DateTime.Now;
                    }
                    else
                    {
                        _db.M_SOB_POINT_API.Add(new M_SOB_POINT_API
                        {
                            NAME = p.name,
                            DESCRIPTION = "",
                            CODE = p.code,
                            LOGO = p.logo ?? "",
                            AMOUNT = p.amount,
                            ADMINFEE = "0",
                            BILLER = p.biller ?? "",
                            CATEGORY = p.category ?? "",
                            ACTIVE = p.active,
                            TYPE_ = p.type ?? "",
                            USERUPDATE = 0,
                            LASTUPDATE = DateTime.Now
                        });
                    }
                }
                await _db.SaveChangesAsync();
                await trx.CommitAsync();

                return Ok(new { success = true, message = $"Produk aktif tersimpan.", raw = json });
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = $"Gagal sync produk: {ex.Message}" });
            }
        }



        // GET: /api/Points/check/3
        [HttpGet("check/{customerId:int}")]
        public async Task<IActionResult> Check(int customerId)
        {
            if (customerId <= 0)
                return Ok(new { success = false, message = "ID customer tidak valid." });

            var rows = await _db.SP_SOB_CEK_POINT_CUSTOMER
                .FromSqlInterpolated($@"EXEC dbo.SP_SOB_CEK_POINT_CUSTOMER @ID_CUST={customerId}")
                .AsNoTracking()
                .ToListAsync();

            var r = rows.FirstOrDefault();
            if (r == null)
                return Ok(new { success = true, data = new PointDto(customerId, null, 0) });

            return Ok(new { success = true, data = new PointDto(r.ID_CUST, r.NAMA, r.Point) });
        }

        // GET: /api/Points/history?customerId=3&month=8&year=2025&q=Voucher&page=1&pageSize=50
        [HttpGet("history")]
        public async Task<IActionResult> GetHistory(
        [FromQuery] int customerId,
        [FromQuery] int? month,
        [FromQuery] int? year,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
        {
            if (customerId <= 0)
                return BadRequest(new { success = false, message = "customerId wajib." });
            if (page <= 0) page = 1;
            if (pageSize <= 0 || pageSize > 500) pageSize = 50;

            // SP Anda pakai VARCHAR untuk MONTH/YEAR → kirim string atau NULL
            string? monthStr = month?.ToString();
            string? yearStr = year?.ToString();

            // Panggil SP (FromSqlInterpolated otomatis bikin parameterized)
            var data = await _db.Set<HistPointDto>()
                .FromSqlInterpolated($"EXEC dbo.SP_SOB_HISTORY_BY_CUST {customerId}, {monthStr}, {yearStr}")
                .ToListAsync();

            // Filter q di memory (case-insensitive)
            var query = data.AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                query = query.Where(t =>
                    (t.Keterangan ?? "").Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (t.Direction ?? "").Contains(term, StringComparison.OrdinalIgnoreCase)
                );
            }

            // Paging + sorting
            var total = query.Count();
            var items = query
                .OrderByDescending(t => t.Tanggal)
                .ThenByDescending(t => t.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return Ok(new
            {
                success = true,
                message = "OK",
                data = new PagedResult<HistPointDto>(total, page, pageSize, items)
            });
        }


        //[HttpPost("redeem")]
        //public async Task<IActionResult> RedeemPoint([FromBody] RedeemPointDto dto)
        //{
        //    try
        //    {
        //        // 1️⃣ Jalankan stored procedure redeem
        //        var rows = await _db.TransactionOutResultDto
        //            .FromSqlInterpolated($@"
        //        EXEC dbo.SP_SOB_INS_TRANSACTION_OUT
        //            @custid={dto.CustomerId},
        //            @IdPoint={dto.IdPoint},
        //            @Hp={dto.Hp},
        //            @username={dto.Username}")
        //            .ToListAsync();

        //        var first = rows.FirstOrDefault();
        //        var ket = first?.Keterangan?.Trim();
        //        var docNo = first?.DocNo?.Trim();

        //        object? sendAyo = null;
        //        object? statusAyo = null;
        //        bool isSuccess = false;

        //        if (!string.IsNullOrWhiteSpace(docNo) &&
        //            string.Equals(ket, "Ok", StringComparison.OrdinalIgnoreCase))
        //        {
        //            // 2️⃣ Ambil data produk terkait transaksi
        //            var idPoint = await _db.T_SOB_TRANSACTION_OUT
        //                .Where(t => t.DOC_NO == docNo)
        //                .Select(t => t.ID_POINT)
        //                .FirstOrDefaultAsync();

        //            var productCode = await _db.VW_M_SOB_POINT_ACTIVE
        //                .Where(v => v.ID_ == idPoint && v.CEK_TERPAKAI == "Active")
        //                .Select(v => v.CODE_)
        //                .FirstOrDefaultAsync();

        //            // ===== Send ke AyoConnect =====
        //            var sendBaseUrl = _cfg["AyoConnect:SendUrl"]
        //                              ?? _cfg["AyoConnect:Url"]
        //                              ?? "https://acum.unichemindo.com/AyoConnect/api/SendAyoConnect";

        //            var qs = new Dictionary<string, string?>
        //            {
        //                ["id_trxn"] = docNo,
        //                ["nama"] = dto.Hp,
        //                ["nomor"] = dto.Hp,
        //                ["product"] = productCode ?? string.Empty
        //            };

        //            var sendUrl = QueryHelpers.AddQueryString(sendBaseUrl, qs!);
        //            var client = _httpFactory.CreateClient();
        //            client.Timeout = TimeSpan.FromSeconds(30);

        //            var sendResp = await client.GetAsync(sendUrl);
        //            var sendBody = await sendResp.Content.ReadAsStringAsync();
        //            sendAyo = new { requestUrl = sendUrl, statusCode = (int)sendResp.StatusCode, response = sendBody };

        //            // ===== Cek status =====
        //            var statusBaseUrl = _cfg["AyoConnect:StatusUrl"]
        //                                ?? sendBaseUrl.Replace("SendAyoConnect", "GetStatusAyoConnect");

        //            var statusUrl = QueryHelpers.AddQueryString(statusBaseUrl, qs!);
        //            var statusResp = await client.GetAsync(statusUrl);
        //            var statusBody = await statusResp.Content.ReadAsStringAsync();
        //            statusAyo = new { requestUrl = statusUrl, statusCode = (int)statusResp.StatusCode, response = statusBody };

        //            // ===== Tentukan success dari JSON =====
        //            try
        //            {
        //                using var doc = JsonDocument.Parse(statusBody);
        //                if (doc.RootElement.TryGetProperty("success", out var sEl))
        //                {
        //                    isSuccess =
        //                        (sEl.ValueKind == JsonValueKind.True) ||
        //                        (sEl.ValueKind == JsonValueKind.String && bool.TryParse(sEl.GetString(), out var b) && b);
        //                }
        //            }
        //            catch { /* abaikan */ }

        //            // Update status PPOB manual tanpa OUTPUT (karena ada trigger)
        //            await _db.Database.ExecuteSqlRawAsync(@"
        //            UPDATE dbo.T_SOB_TRANSACTION_OUT
        //            SET STATUS_PPOB = {0}, UPDATE_DATE = GETDATE()
        //            WHERE DOC_NO = {1}",
        //                isSuccess ? "Sukses" : "Fail", docNo);
        //        }

        //        // ✅ 3️⃣ Kirim notifikasi lewat endpoint send_notification
        //        try
        //        {
        //            var notifBody = new
        //            {
        //                customerId = dto.CustomerId,
        //                title = isSuccess ? "Redeem Berhasil 🎉" : "Redeem Gagal ❌",
        //                body = isSuccess
        //                    ? $"Redeem poin berhasil.\nNo. Transaksi: {docNo}"
        //                    : "Redeem poin gagal diproses. Silakan coba lagi nanti.",
        //                data = new
        //                {
        //                    page = "poinhistory",
        //                    promo_id = docNo ?? "-"
        //                }
        //            };

        //            var notifyUrl = $"{Request.Scheme}://{Request.Host}/api/Points/send_notification";
        //            var client = _httpFactory.CreateClient();
        //            var resp = await client.PostAsJsonAsync(notifyUrl, notifBody);
        //            var respText = await resp.Content.ReadAsStringAsync();

        //            Console.WriteLine($"[Notify] Response: {resp.StatusCode} {respText}");
        //        }
        //        catch (Exception ex)
        //        {
        //            Console.WriteLine($"[Notify] Gagal kirim notifikasi redeem: {ex.Message}");
        //        }

        //        // ✅ 4️⃣ Kembalikan hasil ke frontend
        //        return Ok(new
        //        {
        //            success = true,
        //            message = first?.Keterangan ?? (isSuccess ? "OK" : "Gagal"),
        //            doc_no = docNo,
        //            status = isSuccess ? "Sukses" : "Fail",
        //            sendAyo,
        //            statusAyo,
        //            data = rows
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        // Jika error berat → kirim notifikasi gagal
        //        try
        //        {
        //            var notifyUrl = $"{Request.Scheme}://{Request.Host}/api/Points/send_notification";
        //            var client = _httpFactory.CreateClient();
        //            var payload = new
        //            {
        //                customerId = dto.CustomerId,
        //                title = "Redeem Error ⚠️",
        //                body = $"Terjadi kesalahan sistem: {ex.Message}",
        //                data = new { page = "poinhistory" }
        //            };
        //            await client.PostAsJsonAsync(notifyUrl, payload);
        //        }
        //        catch { }

        //        return Ok(new { success = false, message = $"Gagal redeem: {ex.Message}" });
        //    }
        //}

        [HttpPost("redeem")]
        public async Task<IActionResult> RedeemPoint([FromBody] RedeemPointDto dto)
        {
            try
            {
                // 1️⃣ Jalankan stored procedure redeem
                var rows = await _db.TransactionOutResultDto
                    .FromSqlInterpolated($@"
                    EXEC dbo.SP_SOB_INS_TRANSACTION_OUT
                    @custid={dto.CustomerId},
                    @IdPoint={dto.IdPoint},
                    @Hp={dto.Hp},
                    @username={dto.Username}")
                    .ToListAsync();

                var first = rows.FirstOrDefault();
                var ket = first?.Keterangan?.Trim();
                var docNo = first?.DocNo?.Trim();

                AyoConnectResponse? inquiryResp = null;
                AyoConnectResponse? paymentResp = null;
                AyoConnectResponse? statusResp = null;
                //bool isSuccess = false;
                bool isSuccess = true;

                //if (!string.IsNullOrWhiteSpace(docNo) &&
                //    string.Equals(ket, "Ok", StringComparison.OrdinalIgnoreCase))
                //{
                //    // 2️⃣ Ambil data produk terkait transaksi
                //    var idPoint = await _db.T_SOB_TRANSACTION_OUT
                //        .Where(t => t.DOC_NO == docNo)
                //        .Select(t => t.ID_POINT)
                //        .FirstOrDefaultAsync();

                //    var productCode = await _db.VW_M_SOB_POINT_ACTIVE
                //        .Where(v => v.ID_ == idPoint && v.CEK_TERPAKAI == "Active")
                //        .FirstOrDefaultAsync();

                //    if (string.IsNullOrEmpty(productCode.CODE_))
                //        return Ok(new { success = false, message = "Kode produk tidak ditemukan." });

                //    //ini batasnya

                //    // 🔹 2a. Inquiry ke AyoConnect
                //    inquiryResp = await _ayoService.InquiryAsync(docNo, dto.Hp, dto.Hp, productCode.CODE_);

                //    if (inquiryResp == null || inquiryResp.success == false)
                //    {
                //        return Ok(new
                //        {
                //            success = false,
                //            message = $"Inquiry gagal: {inquiryResp?.message ?? "Tidak ada response"}",
                //            raw = inquiryResp?.raw
                //        });
                //    }

                //    // 🔹 Ambil inquiryId
                //    int inquiryId = 0;
                //    decimal? amount = 0;
                //    string? respCode = inquiryResp.responseCode;
                //    string? respMsg = inquiryResp.message;

                //    try
                //    {
                //        if (inquiryResp.data != null)
                //        {
                //            inquiryId = inquiryResp.data.inquiryId;
                //            amount = inquiryResp.data.amount;
                //        }
                //    }
                //    catch { }

                //    if (inquiryId == 0)
                //        return Ok(new { success = false, message = "InquiryId kosong dari AyoConnect", inquiryResp });

                //    // 🔹 2a.1 Simpan log ke AyoConnect_log
                //    try
                //    {
                //        await _db.Database.ExecuteSqlInterpolatedAsync($@"
                //            INSERT INTO dbo.AyoConnect_log
                //                (customer_name, customer_number, kode_unik, product_code, amount,
                //                 status, inquiry_id, response_code, response_message, date_created)
                //            VALUES
                //                ({dto.Hp}, {dto.Hp}, {docNo}, {productCode}, {amount},
                //                 'Inquiry', {inquiryId}, {respCode}, {respMsg}, {DateTime.Now})
                //        ");
                //    }
                //    catch (Exception logEx)
                //    {
                //        Console.WriteLine($"[AyoConnect_Log] Gagal insert log: {logEx.Message}");
                //    }
                //    // panggil payment
                //    paymentResp = await _ayoService.PaymentAsync(docNo, dto.Hp, dto.Hp, productCode.CODE_, inquiryId, productCode.NILAI_POINT);

                //    // 🔹 2b. Payment ke AyoConnect

                //    if (paymentResp == null || paymentResp.success == false)
                //    {
                //        return Ok(new
                //        {
                //            success = false,
                //            message = $"Payment gagal: {paymentResp?.message ?? "Tidak ada response"}",
                //            raw = paymentResp?.raw
                //        });
                //    }

                //    // 🔹 2c. Get Status ke AyoConnect
                //    statusResp = await _ayoService.GetStatusAsync(docNo, productCode.CODE_, dto.Hp);
                //    isSuccess = statusResp?.success == true;


                //    // 🔹 Update status PPOB di DB
                //    await _db.Database.ExecuteSqlRawAsync(@"
                //        UPDATE dbo.T_SOB_TRANSACTION_OUT
                //        SET STATUS_PPOB = {0}, UPDATE_DATE = GETDATE()
                //        WHERE DOC_NO = {1}",
                //        isSuccess ? "Sukses" : "Fail", docNo);

                //}
              // 🔹 Update status PPOB di DB
                    await _db.Database.ExecuteSqlRawAsync(@"
                        UPDATE dbo.T_SOB_TRANSACTION_OUT
                        SET STATUS_PPOB = {0}, UPDATE_DATE = GETDATE()
                        WHERE DOC_NO = {1}",
                        isSuccess ? "Sukses" : "Fail", docNo);
            // ✅ 3️⃣ Kirim notifikasi ke user
            try
                {
                    var notifBody = new
                    {
                        customerId = dto.CustomerId,
                        title = isSuccess ? "Redeem Berhasil 🎉" : "Redeem Gagal ❌",
                        body = isSuccess
                            ? $"Redeem poin berhasil.\nNo. Transaksi: {docNo}"
                            : $"Redeem poin gagal diproses. Silakan coba lagi nanti.",
                        data = new { page = "poinhistory", promo_id = docNo ?? "-" }
                    };

                    var notifyUrl = $"{Request.Scheme}://{Request.Host}/api/Points/send_notification";
                    var client = _httpFactory.CreateClient();
                    var resp = await client.PostAsJsonAsync(notifyUrl, notifBody);
                    var respText = await resp.Content.ReadAsStringAsync();

                    Console.WriteLine($"[Notify] Response: {resp.StatusCode} {respText}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Notify] Gagal kirim notifikasi redeem: {ex.Message}");
                }

                // ✅ 4️⃣ Return hasil lengkap
                return Ok(new
                {
                    success = true,
                    message = first?.Keterangan ?? (isSuccess ? "OK" : "Gagal"),
                    doc_no = docNo,
                    status = isSuccess ? "Sukses" : "Fail",
                    inquiry = inquiryResp,
                    payment = paymentResp,
                    statusAyo = statusResp
                });
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = $"Gagal redeem: {ex.Message}" });
            }
        }


        private static string NormalizeMsisdn(string hp)
            {
                if (string.IsNullOrWhiteSpace(hp)) return "";
                var p = new string(hp.Where(char.IsDigit).ToArray());
                if (p.StartsWith("62")) p = "0" + p[2..];
                if (!p.StartsWith("0")) p = "0" + p;
                return p;
            }


        [HttpPost("pin/verify")]
        public async Task<IActionResult> VerifyPin([FromBody] PinVerifyRequestDto dto)
        {
            try
            {
                // 1) Cari customer (untuk ambil nomor HP)
                //    CATATAN: sesuaikan properti entity M_SOB_CUST (mis. ID_ & NO_HP/HP)
                var cust = await _db.M_SOB_CUST
                    .FirstOrDefaultAsync(x => x.ID_CUST == dto.ID_CUST);

                if (cust == null)
                {
                    return Ok(new ApiResponse
                    {
                        Success = false,
                        Code = "PIN_USER_NOT_FOUND",
                        Message = "Customer tidak ditemukan."
                    });
                }

                // 2) Cari record OTP berdasarkan NO_HP
                var   rec = await _db.M_SOB_CUST_OTP.FirstOrDefaultAsync(x => x.ID_CUST_OTP == cust.ID_CUST_OTP);

                if (rec == null)
                {
                    return Ok(new ApiResponse
                    {
                        Success = false,
                        Code = "PIN_RECORD_NOT_FOUND",
                        Message = "Data PIN tidak ditemukan."
                    });
                }

                // 3) Cek blokir
                if (rec.ISBLOCKED == true)
                {
                    return Ok(new ApiResponse
                    {
                        Success = false,
                        Code = "PIN_LOCKED",
                        Message = "PIN terblokir. Hubungi admin untuk membuka blokir."
                    });
                }

                // 4) Validasi PIN
                var inputPin = (dto.PIN ?? "").Trim();
                var storedPin = (rec.PIN ?? "").Trim();

                if (string.IsNullOrEmpty(inputPin))
                {
                    return Ok(new ApiResponse
                    {
                        Success = false,
                        Code = "PIN_REQUIRED",
                        Message = "PIN wajib diisi."
                    });
                }

                if (!string.Equals(inputPin, storedPin, StringComparison.Ordinal))
                {
                    return Ok(new ApiResponse
                    {
                        Success = false,
                        Code = rec.ISBLOCKED == true ? "PIN_LOCKED" : "PIN_INVALID",
                        Message = rec.ISBLOCKED == true
                            ? "PIN salah berulang. PIN terblokir."
                            : "PIN salah.",
                        AttemptsLeft = 0
                    });
                }

                // 5) PIN benar → reset attempt
                rec.ATTEMPT = 0;
                await _db.SaveChangesAsync();

                // 6) Sukses verifikasi
                return Ok(new ApiResponse
                {
                    Success = true,
                    Code = "PIN_OK",
                    Message = "OK",
                    Data = new
                    {
                        id_cust = dto.ID_CUST,
                        no_hp = rec.NO_HP
                    }
                });
            }
            catch (Exception ex)
            {
                return Ok(new ApiResponse
                {
                    Success = false,
                    Code = "PIN_VERIFY_ERROR",
                    Message = $"Gagal verifikasi PIN: {ex.Message}"
                });
            }
        }

        [HttpPost("notif_update_token")]
        [AllowAnonymous] // supaya bisa dipanggil saat access token expired
        public async Task<IActionResult> UpdateToken([FromBody] DeviceTokenDto dto)
        {
            if (dto.CustomerId <= 0 || string.IsNullOrEmpty(dto.Token))
                return BadRequest(new { success = false, message = "CustomerId & Token wajib diisi" });
           
            var existing = await _db.M_SOB_DEVICE_TOKEN
                .FirstOrDefaultAsync(x => x.ID_CUST == dto.CustomerId && x.DEVICE_TOKEN == dto.Token);


            if (existing == null)
            {
                _db.M_SOB_DEVICE_TOKEN.Add(new M_SOB_DEVICE_TOKEN
                {
                    ID_CUST = dto.CustomerId,
                    DEVICE_TOKEN = dto.Token,
                    DEVICE_PLATFORM = dto.Platform, // 👈 simpan platform
                    CREATE_BY = dto.UserId,
                    CREATE_DATE = DateTime.Now,
                    UPDATE_BY = dto.UserId,
                    UPDATE_DATE = DateTime.Now
                });
            }
            else
            {
                existing.UPDATE_BY = dto.UserId;
                existing.UPDATE_DATE = DateTime.Now;
            }
            //// 🧹 Bersihkan token tidak valid atau kadaluarsa (> 30 hari)
            //var limitDate = DateTime.Now.AddDays(-30);
            //var expiredTokens = _db.M_SOB_DEVICE_TOKEN
            ////    .Where(t => t.UPDATE_DATE < limitDate);

            //_db.M_SOB_DEVICE_TOKEN.RemoveRange(expiredTokens);

            await _db.SaveChangesAsync();
            return Ok(new { success = true, message = "Token tersimpan" });
        }

        [HttpPost("notif_delete_token")]
        [AllowAnonymous]
        public async Task<IActionResult> DeleteToken([FromBody] DeviceTokenDto dto)
        {
            if (dto.CustomerId <= 0 || string.IsNullOrWhiteSpace(dto.Token))
                return BadRequest(new { success = false, message = "CustomerId & Token wajib diisi" });

            var existing = await _db.M_SOB_DEVICE_TOKEN
                .FirstOrDefaultAsync(x => x.ID_CUST == dto.CustomerId && x.DEVICE_TOKEN == dto.Token);

            if (existing != null)
            {
                _db.M_SOB_DEVICE_TOKEN.Remove(existing);
                await _db.SaveChangesAsync();
                return Ok(new { success = true, message = "Token dihapus" });
            }

            return Ok(new { success = true, message = "Token tidak ditemukan" });
        }


        [HttpPost("send_notification")]
        [AllowAnonymous] // supaya bisa dipanggil saat access token expired
        public async Task<IActionResult> SendNotification([FromBody] NotificationDto dto)
        {
            var tokens = await _db.M_SOB_DEVICE_TOKEN
                .Where(t => t.ID_CUST == dto.CustomerId)
                .Select(t => t.DEVICE_TOKEN)
                .ToListAsync();

            if (!tokens.Any())
                return Ok(new { success = false, message = "Belum ada device token terdaftar untuk customer ini." });

            int sent = 0;
            foreach (var token in tokens)
            {
                var ok = await _fcm.SendAsync(token, dto.Title, dto.Body, dto.Data);
                if (ok) sent++;
            }

            return Ok(new
            {
                success = sent > 0,
                sent,
                message = $"Notifikasi dikirim ke {sent} dari {tokens.Count} device"
            });
        }

        [HttpPost("send_email_admin")]
        [AllowAnonymous]
        public async Task<IActionResult> SendEmailToAllAdmin()
        {
            try
            {
                var adminEmails = await _db.M_SOB_APPUSER
                    .Where(u => u.ISACTIVE == true && !string.IsNullOrEmpty(u.EMAIL))
                    .Select(u => u.EMAIL!)
                    .ToListAsync();

                if (!adminEmails.Any())
                    return Ok(new { success = false, message = "Tidak ada admin aktif dengan email terdaftar." });

                var pendingTrx = await (
                    from t in _db.T_SOB_TRANSACTION_OUT
                    join c in _db.M_SOB_CUST on t.ID_CUST equals c.ID_CUST into custJoin
                    from c in custJoin.DefaultIfEmpty()
                    join v in _db.M_SOB_POINT on t.ID_POINT equals v.ID_ into pointJoin
                    from v in pointJoin.DefaultIfEmpty()
                    where t.STATUS_PPOB == "Pending"
                    orderby t.CREATE_DATE descending
                    select new
                    {
                        t.DOC_NO,
                        t.ID_CUST,
                        CustomerName = c != null ? c.NAMA : "-",
                        t.ITEM_NO,
                        t.HADIAH,
                        t.NOMINAL_HADIAH,
                        t.NO_HP_HADIAH,
                        t.CREATE_DATE,
                        t.ID_POINT,
                        DisplayPoint = v != null ? v.DISPLAY_POINT : 0
                    })
                    .Take(50)
                    .ToListAsync();

                if (!pendingTrx.Any())
                    return Ok(new { success = false, message = "Tidak ada transaksi dengan status Pending." });

                // 🔹 Build isi email HTML
                var sb = new StringBuilder();
                sb.AppendLine("<h2 style='color:#007bff;'>📋 Laporan Transaksi PPOB Pending</h2>");
                sb.AppendLine($"<p>Tanggal laporan: <b>{DateTime.Now:dddd, dd MMMM yyyy HH:mm}</b></p>");
                sb.AppendLine("<table style='border-collapse:collapse;width:100%;font-size:13px;'>");
                sb.AppendLine("<tr style='background-color:#007bff;color:white;'>");
                sb.AppendLine("<th>No</th><th>Doc No</th><th>Customer</th><th>Item</th><th>Hadiah</th><th>Point</th><th>HP</th><th>Tanggal</th>");
                sb.AppendLine("</tr>");
                int no = 1;
                foreach (var t in pendingTrx)
                {
                    var bg = no % 2 == 0 ? "#f9f9f9" : "#ffffff";
                    sb.AppendLine($"<tr style='background-color:{bg};'><td>{no++}</td><td>{t.DOC_NO}</td><td>{t.ID_CUST} - {t.CustomerName}</td><td>{t.ITEM_NO}</td><td>{t.HADIAH}</td><td align='right'>{t.DisplayPoint:N0}</td><td>{t.NO_HP_HADIAH}</td><td>{t.CREATE_DATE:dd/MM/yyyy HH:mm}</td></tr>");
                }
                sb.AppendLine("</table>");
                var htmlBody = BuildEmailBody(sb.ToString());

                var success = await _mail.SendEmailAsync(
                    adminEmails, // langsung pass List<string> dari query
                    "🚨 Pemberitahuan: Transaksi PPOB Pending di SOBAT",
                    htmlBody
                );


                return Ok(new
                {
                    success = true,
                    message = $"Email terkirim ke {adminEmails.Count} admin.",
                    totalPending = pendingTrx.Count
                });
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = $"Gagal kirim email admin: {ex.Message}" });
            }
        }

        [HttpPost("send_email")]
        [AllowAnonymous]
        public async Task<IActionResult> SendEmail([FromBody] EmailRequestDto dto)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(dto.Recipients))
                    return BadRequest(new { success = false, message = "Recipient tidak boleh kosong." });

                if (string.IsNullOrWhiteSpace(dto.Subject))
                    return BadRequest(new { success = false, message = "Subject tidak boleh kosong." });

                // ✅ Bangun body HTML dari template yang sudah kamu buat
                var bodyHtml = BuildEmailBody(dto.Content);

                // 🔹 Gunakan MailService
                bool sent = await _mail.SendEmailAsync(dto.Recipients, dto.Subject, bodyHtml);

                if (!sent)
                    return Ok(new { success = false, message = $"Gagal kirim email ke {dto.Recipients}" });

                return Ok(new { success = true, message = $"Email berhasil dikirim ke {dto.Recipients}" });
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = $"Gagal kirim email: {ex.Message}" });
            }
        }


        // ===== Helper: Build Email Body Template =====
        private string BuildEmailBody(string content)
        {
            var html = $@"
            <!DOCTYPE html>
            <html lang='id'>
            <head>
                <meta charset='UTF-8'>
                <meta name='viewport' content='width=device-width, initial-scale=1.0'>
                <style>
                    body {{
                        font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
                        background-color: #f4f4f7;
                        margin: 0;
                        padding: 0;
                        color: #333;
                    }}
                    .container {{
                        max-width: 600px;
                        margin: 30px auto;
                        background-color: #fff;
                        border-radius: 10px;
                        box-shadow: 0 2px 6px rgba(0,0,0,0.1);
                        overflow: hidden;
                    }}
                    .header {{
                        background-color: #007bff;
                        color: #fff;
                        padding: 15px 20px;
                        text-align: center;
                        font-size: 20px;
                        font-weight: bold;
                    }}
                    .content {{
                        padding: 25px 20px;
                        line-height: 1.6;
                        font-size: 15px;
                    }}
                    .content p {{
                        margin-bottom: 10px;
                    }}
                    .footer {{
                        background-color: #f1f1f1;
                        padding: 10px;
                        text-align: center;
                        font-size: 12px;
                        color: #777;
                    }}
                    a.button {{
                        background-color: #007bff;
                        color: #fff;
                        padding: 10px 16px;
                        text-decoration: none;
                        border-radius: 6px;
                        display: inline-block;
                        margin-top: 15px;
                    }}
                </style>
            </head>
            <body>
                <div class='container'>
                    <div class='header'>
                        SOBAT - Aquaproof
                    </div>
                    <div class='content'>
                        {content}
                    </div>
                    <div class='footer'>
                        &copy; {DateTime.Now.Year} PT Adi Cakra Utama Mulia. All rights reserved.<br/>
                        Email ini dikirim otomatis oleh sistem SOBAT.
                    </div>
                </div>
            </body>
            </html>";
            return html;
        }

        // ==============================================================
        //  JOB 1️⃣ : Jalankan Stored Procedure SP_SOB_JOB_POINT
        // ==============================================================
        [HttpPost("run_job_point")]
        [AllowAnonymous]
        public async Task<IActionResult> RunJobPoint()
        {
            try
            {
                _ = await _db.Database.ExecuteSqlRawAsync("EXEC dbo.SP_SOB_JOB_POINT");

                return Ok(new
                {
                    success = true,
                    message = "Stored procedure [SP_SOB_JOB_POINT] berhasil dijalankan.",
                    timestamp = DateTime.Now
                });
            }
            catch (Exception ex)
            {
                return Ok(new
                {
                    success = false,
                    message = $"Gagal menjalankan SP_SOB_JOB_POINT: {ex.Message}",
                    timestamp = DateTime.Now
                });
            }
        }

        // ==============================================================
        //  JOB 2️⃣ : Jalankan Stored Procedure SP_SOB_JOB
        // ==============================================================
        [HttpPost("run_job")]
        [AllowAnonymous]
        public async Task<IActionResult> RunJob()
        {
            try
            {
                _ = await _db.Database.ExecuteSqlRawAsync("EXEC dbo.SP_SOB_JOB");

                return Ok(new
                {
                    success = true,
                    message = "Stored procedure [SP_SOB_JOB] berhasil dijalankan.",
                    timestamp = DateTime.Now
                });
            }
            catch (Exception ex)
            {
                return Ok(new
                {
                    success = false,
                    message = $"Gagal menjalankan SP_SOB_JOB: {ex.Message}",
                    timestamp = DateTime.Now
                });
            }
        }


        [HttpGet("check_status_ayoconnect")]
        [AllowAnonymous]
        public async Task<IActionResult> CheckStatusAyoConnect([FromQuery] string id_trxn, [FromQuery] string product, [FromQuery] string nomor)
        {
            try
            {
                var result = await _ayoService.GetStatusAsync(id_trxn, product, nomor);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return Ok(new { success = false, message = $"Gagal cek status: {ex.Message}" });
            }
        }


    }
}

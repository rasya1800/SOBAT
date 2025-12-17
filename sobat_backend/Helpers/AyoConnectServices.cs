using Jose;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using sobat_backend.Data;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Security.Cryptography;
using System.Text;

namespace sobat_backend.Services
{
    public class AyoConnectService
    {
        private readonly AppDbContext _db;
        private readonly IHttpClientFactory _http;
        private readonly ILogger<AyoConnectService> _logger;

        public AyoConnectService(AppDbContext db, IHttpClientFactory http, ILogger<AyoConnectService> logger)
        {
            _db = db;
            _http = http;
            _logger = logger;
        }

        // ======================================================
        // 🔹 Helper: ambil konfigurasi aktif dari DB
        // ======================================================
        private async Task<AyoConnectConfig?> GetConfigAsync()
        {
            return await _db.AyoConnect_Konfigurasi.AsNoTracking()
                .OrderBy(x => x.id_key)
                .FirstOrDefaultAsync();
        }

        // ======================================================
        // 🔹 Helper: buat JWT HMAC-SHA256 manual (AyoConnect style)
        // ======================================================
        private static string CreateJwt(string payload, string secret)
        {
            var header = "{\"alg\":\"HS256\",\"typ\":\"JWT\"}";
            var h64 = Base64UrlEncode(Encoding.UTF8.GetBytes(header));
            var p64 = Base64UrlEncode(Encoding.UTF8.GetBytes(payload));
            var unsigned = $"{h64}.{p64}";

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var sig = hmac.ComputeHash(Encoding.UTF8.GetBytes(unsigned));
            var s64 = Base64UrlEncode(sig);

            return $"{unsigned}.{s64}";
        }

        private static string Base64UrlEncode(byte[] input)
        {
            return Convert.ToBase64String(input)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }

        // ======================================================
        // 1️⃣ Inquiry
        // ======================================================
        public async Task<AyoConnectResponse> InquiryAsync(string idTrx, string nama, string nomor, string product)
        {
            var cfg = await GetConfigAsync();
            if (cfg == null)
                return new AyoConnectResponse
                {
                    success = false,
                    message = "Konfigurasi AyoConnect tidak ditemukan di DB."
                };

            // 🔹 Body request lengkap
            var bodyObj = new
            {
                partnerId = cfg.api_key,
                refNumber = idTrx,         // penting supaya terhubung antar API
                productCode = product,
                accountNumber = nomor
            };

            var jsonBody = JsonConvert.SerializeObject(bodyObj);
            var token = JWT.Encode(bodyObj, Encoding.UTF8.GetBytes(cfg.api_secret), JwsAlgorithm.HS256);

            var client = _http.CreateClient();
            var req = new HttpRequestMessage(HttpMethod.Post, cfg.link_inquiry);
            req.Headers.TryAddWithoutValidation("KEY", cfg.api_key);
            req.Headers.TryAddWithoutValidation("VERSION", "2.0");
            req.Headers.TryAddWithoutValidation("TOKEN", token);
            req.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            var resp = await client.SendAsync(req);
            var content = await resp.Content.ReadAsStringAsync();

            string normalized = NormalizeMessageField(content);

            _logger.LogInformation("[AyoConnect-Inquiry] {Status} RAW={Raw} NORMALIZED={Normalized}",
                resp.StatusCode, content, normalized);

            if (!resp.IsSuccessStatusCode)
                return new AyoConnectResponse
                {
                    success = false,
                    message = "Gagal Inquiry ke AyoConnect",
                    raw = content
                };

            return JsonConvert.DeserializeObject<AyoConnectResponse>(normalized)!;
        }

        // ======================================================
        // 2️⃣ Payment
        // ======================================================
        public async Task<AyoConnectResponse> PaymentAsync(string idTrx, string nama, string nomor, string product, int inquiryId, decimal amount)
        {
            var cfg = await GetConfigAsync();
            if (cfg == null)
                return new AyoConnectResponse { success = false, message = "Konfigurasi AyoConnect tidak ditemukan di DB." };

            var bodyObj = new
            {
                partnerId = cfg.api_key,
                refNumber = idTrx,        // harus di atas
                inquiryId = inquiryId,
                productCode = product,
                accountNumber = nomor,
                amount = amount
            };

            var jsonBody = JsonConvert.SerializeObject(bodyObj);
            var token = JWT.Encode(jsonBody, Encoding.UTF8.GetBytes(cfg.api_secret), JwsAlgorithm.HS256);

            var client = _http.CreateClient();
            var req = new HttpRequestMessage(HttpMethod.Post, cfg.link_payment);
            req.Headers.TryAddWithoutValidation("KEY", cfg.api_key);
            req.Headers.TryAddWithoutValidation("VERSION", "2.0");
            req.Headers.TryAddWithoutValidation("TOKEN", token);
            req.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            var resp = await client.SendAsync(req);
            var content = await resp.Content.ReadAsStringAsync();
            string normalized = NormalizeMessageField(content);
            _logger.LogInformation("[AyoConnect-Payment] {Status} {Body}", resp.StatusCode, normalized);
            var result = JsonConvert.DeserializeObject<AyoConnectResponse>(normalized)!;

            // 🧾 INSERT LOG
            try
            {
                var data = result.data as JObject;
                var log = new AyoConnectLog
                {
                    customer_name = nama,
                    customer_number = nomor,
                    kode_unik = idTrx,
                    product_code = product,
                    amount = Convert.ToDecimal(data?["amount"]?.ToString() ?? amount.ToString()),
                    status = "Payment",
                    inquiry_id = inquiryId.ToString(),
                    response_code = result.responseCode,
                    response_message = result.message,
                    date_created = DateTime.Now
                };

                _db.AyoConnect_Log.Add(log);
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning("[AyoConnect-Payment] Gagal insert log: {Msg}", ex.Message);
            }

            if (!resp.IsSuccessStatusCode)
                return new AyoConnectResponse { success = false, message = "Gagal Payment ke AyoConnect", raw = content };

            return JsonConvert.DeserializeObject<AyoConnectResponse>(normalized)!;
        }

        // ======================================================
        // 3️⃣ Status
        // ======================================================
        public async Task<AyoConnectResponse> GetStatusAsync(string idTrx, string product, string nomor)
        {
            var cfg = await GetConfigAsync();
            if (cfg == null)
                return new AyoConnectResponse
                {
                    success = false,
                    message = "Konfigurasi AyoConnect tidak ditemukan di DB."
                };

            // =====================================================
            // 1️⃣ PANGGIL /bill/status (untuk update status saja)
            // =====================================================
            var bodyObj = new
            {
                partnerId = cfg.api_key,
                refNumber = idTrx,
                productCode = product,
                accountNumber = nomor
            };

            var jsonBody = JsonConvert.SerializeObject(bodyObj);
            var token = JWT.Encode(jsonBody, Encoding.UTF8.GetBytes(cfg.api_secret), JwsAlgorithm.HS256);

            var client = _http.CreateClient();
            var req = new HttpRequestMessage(HttpMethod.Post, cfg.link_status);
            req.Headers.TryAddWithoutValidation("KEY", cfg.api_key);
            req.Headers.TryAddWithoutValidation("VERSION", "2.0");
            req.Headers.TryAddWithoutValidation("TOKEN", token);
            req.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            var resp = await client.SendAsync(req);
            var content = await resp.Content.ReadAsStringAsync();

            string normalized = NormalizeMessageField(content);
            _logger.LogInformation("[AyoConnect-Status] {Status} {Body}", resp.StatusCode, normalized);

            // Deserialize status API
            var statusResp = JsonConvert.DeserializeObject<AyoConnectResponse>(normalized)!;
            var respCode = statusResp?.responseCode;
            var respMsg = statusResp?.message;

            // =====================================================
            // 2️⃣ AMBIL DATA DARI TABEL LOG
            // =====================================================
            var log = await _db.AyoConnect_Log
            .AsNoTracking()
            .Where(x => x.kode_unik == idTrx && x.inquiry_id != null)
            .OrderByDescending(x => x.date_created)
            .FirstOrDefaultAsync();

            if (log == null)
            {
                return new AyoConnectResponse
                {
                    success = false,
                    message = "Data transaksi tidak ditemukan di log AyoConnect.",
                    responseCode = respCode,
                    data = new { },
                    raw = content
                };
            }

            // =====================================================
            // 3️⃣ BANGUN OBJEK DATA DARI LOG
            // =====================================================
            var dataObj = new
            {
                inquiryId = log.inquiry_id,
                accountNumber = log.customer_number,
                customerName = log.customer_name,
                productName = log.product_code,
                productCode = log.product_code,
                category = "",
                amount = log.amount ?? 0,
                totalAdmin = 0,
                processingFee = 0,
                denom = "",
                validity = "",
                description = respMsg,
                customerDetails = new object[] { },
                billDetails = new object[] { },
                productDetails = new object[] { },
                extraFields = new object[] { }
            };

            // =====================================================
            // 3️⃣ SIMPAN KE AyoConnect_Log (insert status)
            // =====================================================
            try
            {
                var logStatus = new AyoConnectLog
                {
                    customer_name = log?.customer_name ?? nomor,
                    customer_number = log?.customer_number ?? nomor,
                    kode_unik = idTrx,
                    product_code = product,
                    amount = log.amount,
                    status = "Status",  // ✅ menandakan ini log hasil GetStatus
                    inquiry_id = log.inquiry_id,
                    response_code = respCode,
                    response_message = respMsg,
                    date_created = DateTime.Now
                };

                _db.AyoConnect_Log.Add(logStatus);
                await _db.SaveChangesAsync();

                _logger.LogInformation("[AyoConnect-Status] Log berhasil disimpan untuk {DocNo}", idTrx);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("[AyoConnect-Status] Gagal insert log ke DB untuk {DocNo}: {Msg}", idTrx, ex.Message);
            }

            // =====================================================
            // 4️⃣ GABUNGKAN KE RESPONSE
            // =====================================================
            return new AyoConnectResponse
            {
                success = statusResp.success,
                message = respMsg ?? "OK",
                responseCode = respCode ?? "0",
                data = dataObj,
                raw = normalized
            };
        }



        private static string NormalizeMessageField(string json)
        {
            try
            {
                var jObj = Newtonsoft.Json.Linq.JObject.Parse(json);

                if (jObj["message"] is Newtonsoft.Json.Linq.JObject msgObj)
                {
                    string en = msgObj["EN"]?.ToString() ?? "";
                    string id = msgObj["ID"]?.ToString() ?? "";
                    jObj["message"] = $"{en} ({id})".Trim();
                }

                if (jObj["responseCode"] != null &&
                    jObj["responseCode"].Type == Newtonsoft.Json.Linq.JTokenType.Integer)
                {
                    jObj["responseCode"] = jObj["responseCode"]!.Value<int>().ToString();
                }

                return jObj.ToString();
            }
            catch
            {
                return json;
            }
        }

    }



    // ======================================================
    // Entity (map ke tabel AyoConnect_Konfigurasi)
    // ======================================================
    public class AyoConnectConfig
    {
        [Key] // ✅ menandakan ini adalah primary key
        public int id_key { get; set; }
        public string api_key { get; set; } = "";
        public string api_secret { get; set; } = "";
        public string? header_token { get; set; }
        public string link_inquiry { get; set; } = "";
        public string link_payment { get; set; } = "";
        public string link_status { get; set; } = "";
    }

    public class AyoConnectLog
    {
        [Key] // ✅ menandakan ini adalah primary key
        public int id_trxn { get; set; }

        [StringLength(50)]
        public string? customer_name { get; set; }

        [StringLength(50)]
        public string? customer_number { get; set; }

        [StringLength(50)]
        public string? kode_unik { get; set; }

        [StringLength(50)]
        public string? product_code { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? amount { get; set; }

        [StringLength(10)]
        public string? status { get; set; }

        [StringLength(50)]
        public string? inquiry_id { get; set; }

        [StringLength(50)]
        public string? response_code { get; set; }

        public string? response_message { get; set; }

        public DateTime? date_created { get; set; }
    }

    // ======================================================
    // DTO Response dari AyoConnect
    // ======================================================
    public class AyoConnectResponse
    {
        public bool success { get; set; }
        public string? message { get; set; }
        public string? responseCode { get; set; }
        public dynamic? data { get; set; }
        public string? raw { get; set; }
    }
}

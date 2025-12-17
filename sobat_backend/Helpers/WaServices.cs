using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using sobat_backend.Data;
using sobat_backend.Models;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace sobat_backend.Services;

public class WaService
{
    private readonly WaApiContext _waDb;
    private readonly IHttpClientFactory _http;
    private readonly ILogger<WaService> _logger;

    public WaService(WaApiContext waDb, IHttpClientFactory http, ILogger<WaService> logger)
    {
        _waDb = waDb;
        _http = http;
        _logger = logger;
    }

    public async Task<(bool ok, string message)> SendOtpAsync(string rawHp, string otp, CancellationToken ct = default)
    {
        var hp = NormalizeMsisdn(rawHp);

        // 1️⃣ Ambil konfigurasi dengan ID = 'USER'
        var cfg = await _waDb.Konfigurasi
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == "USER", ct);

        if (cfg == null)
            return (false, "Configuration with ID='USER' not found.");

        // 2️⃣ Refresh token jika sudah kadaluarsa
        if (cfg.ExpiredToken.HasValue && cfg.ExpiredToken.Value < DateTime.UtcNow)
        {
            var refreshReq = new
            {
                client_id = cfg.ClientId,
                client_secret = cfg.ClientSecret,
                grant_type = "refresh_token",
                refresh_token = cfg.RefreshToken
            };

            var http = _http.CreateClient();
            var res = await http.PostAsJsonAsync("https://chat-service.qontak.com/oauth/token", refreshReq, ct);
            if (!res.IsSuccessStatusCode)
                return (false, "Failed to refresh token.");

            var json = await res.Content.ReadAsStringAsync(ct);

            Console.WriteLine("====== Qontak API Response ======");
            Console.WriteLine(json);
            Console.WriteLine("=================================");

            using var doc = JsonDocument.Parse(json);

            var newToken = doc.RootElement.GetProperty("access_token").GetString();
            var newRefresh = doc.RootElement.GetProperty("refresh_token").GetString();

            // update DB
            var upd = await _waDb.Konfigurasi.FirstAsync(x => x.Id == "USER", ct);
            upd.Token = newToken;
            upd.RefreshToken = newRefresh ?? upd.RefreshToken;
            upd.ExpiredToken = DateTime.UtcNow.AddHours(1);
            await _waDb.SaveChangesAsync(ct);

            cfg.Token = upd.Token;
        }

        // 3️⃣ Ambil template OTP
        var tpl = await _waDb.Template
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.CodeTemplate == "OTP", ct);

        if (tpl == null)
            return (false, "Template OTP not found.");

        // 4️⃣ Build body WhatsApp (mengikuti SendWAController lama)
        var rawName = $"SB-{rawHp}";
        var otpNumber = otp; // ambil langsung dari generator

        // 4️⃣ Build body WhatsApp
        var payload = new
        {
            to_number = hp,
            to_name = $"SB-{rawHp}",
            message_template_id = tpl.IdTemplate,
            channel_integration_id = cfg.ChannelId,
            language = new { code = "id" },
            parameters = new
            {
                body = new[]
                {
            new
            {
                key = otp,
                value = "a_1",
                value_text = $"SB-{otp}"
            }
        },
                buttons = new[]
                {
                    new { index = "0", type = "url", value = otp }
                }
            }
        };


        // 4️⃣ Serialize dan kirim
        string jsonPayload = JsonConvert.SerializeObject(payload, Formatting.Indented);
        Console.WriteLine("==== JSON FINAL ====");
        Console.WriteLine(jsonPayload);
        Console.WriteLine("====================");

        var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

        var client = _http.CreateClient();
        var token = cfg.Token?.StartsWith("Bearer ") == true ? cfg.Token : "Bearer " + cfg.Token;
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", token);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var resp = await client.PostAsync(
            "https://chat-service.qontak.com/api/open/v1/broadcasts/whatsapp/direct",
            content, ct);

        var body = await resp.Content.ReadAsStringAsync(ct);
        Console.WriteLine("==== RESPONSE QONTAK ====");
        Console.WriteLine(body);
        Console.WriteLine("=========================");

        // 🧩 Tambahkan log info lebih detail
        var logMessage = $"[WA API] Status: {(int)resp.StatusCode} {resp.ReasonPhrase}\nResponse: {body}";

        // Jika gagal, kirimkan isi body agar tahu kenapa
        if (!resp.IsSuccessStatusCode)
            return (false, $"Failed to send WhatsApp: {logMessage}");

        return (true, logMessage);
    }

    private static string NormalizeMsisdn(string input)
    {
        var digits = new string(input.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("62")) return digits;
        if (digits.StartsWith("0")) return "62" + digits[1..];
        return "62" + digits;
    }
}

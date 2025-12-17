using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Json;
using System.Text.Json;

namespace sobat_backend.Pages;

public class LoginModel : PageModel
{
    private readonly IHttpClientFactory _httpFactory;

    public LoginModel(IHttpClientFactory httpFactory)
    {
        _httpFactory = httpFactory;
    }

    [BindProperty] public string Username { get; set; } = string.Empty; // WinLoginName
    [BindProperty] public string Password { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Username dan Password wajib diisi.";
            return Page();
        }

        try
        {
            // Panggil API di project yang sama (pakai host saat ini)
            var client = _httpFactory.CreateClient();
            client.BaseAddress = new Uri($"{Request.Scheme}://{Request.Host}");
            client.BaseAddress = new Uri($"{Request.Scheme}://{Request.Host}");

            var payload = new { winLoginName = Username.Trim(), Password = Password };
            var resp = await client.PostAsJsonAsync("https://acum-sobat-dev.azurewebsites.net/api/AppUserAuth/auth_login_forward", payload);

            if (!resp.IsSuccessStatusCode)
            {
                ErrorMessage = $"Login gagal (HTTP {(int)resp.StatusCode}).";
                return Page();
            }

            using var stream = await resp.Content.ReadAsStreamAsync();
            using var json = await JsonDocument.ParseAsync(stream);

            var root = json.RootElement;
            var success = root.TryGetProperty("success", out var sEl) && sEl.GetBoolean();
            if (!success)
            {
                ErrorMessage = root.TryGetProperty("message", out var mEl) ? mEl.GetString() : "Login gagal.";
                return Page();
            }

            // token
            var tokenEl = root.GetProperty("token");
            var accessToken = tokenEl.GetProperty("accessToken").GetString() ?? "";
            var expUtc = tokenEl.TryGetProperty("expiresAtUtc", out var expEl) ? expEl.GetString() : null;
            var refresh = root.GetProperty("refreshToken").GetString() ?? "";

            // (opsional) nama tampilan dari appuser
            var displayName = Username;
            var appUserId = 0;
            if (root.TryGetProperty("appuser", out var au))
            {
                if (au.TryGetProperty("NAMA", out var nm) && !string.IsNullOrWhiteSpace(nm.GetString()))
                    displayName = nm.GetString()!;

                if (au.TryGetProperty("appuseR_ID", out var idEl) && idEl.ValueKind is JsonValueKind.Number)
                    appUserId = idEl.GetInt32();
            }

            // Simpan ke Session
            HttpContext.Session.SetString("IsLoggedIn", "true");
            HttpContext.Session.SetString("UserName", displayName);
            HttpContext.Session.SetInt32("appuseR_ID", appUserId);
            HttpContext.Session.SetString("accessToken", accessToken);
            HttpContext.Session.SetString("refreshToken", refresh);
            if (!string.IsNullOrEmpty(expUtc))
                HttpContext.Session.SetString("accessTokenExpUtc", expUtc);

            return RedirectToPage("/Dashboard/Beranda");
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Terjadi kesalahan: {ex.Message}";
            return Page();
        }
    }
}

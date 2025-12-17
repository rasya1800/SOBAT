// Pages/Logout.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Json;

namespace sobat_backend.Pages;

public class LogoutModel : PageModel
{
    private readonly IHttpClientFactory _httpFactory;
    public LogoutModel(IHttpClientFactory httpFactory) => _httpFactory = httpFactory;

    public IActionResult OnGet()
    {
        // Jika user menavigasi GET ke /Logout, langsung arahkan ke /Login
        return RedirectToPage("/Login");
    }

    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OnPostAsync()
    {
        var client = _httpFactory.CreateClient();
        client.BaseAddress = new Uri($"{Request.Scheme}://{Request.Host}");

        // Ambil refresh token dari session
        var refreshToken = HttpContext.Session.GetString("refreshToken") ?? string.Empty;

        try
        {
            // Panggil API logout (AllowAnonymous, tidak butuh Bearer)
            if (!string.IsNullOrEmpty(refreshToken))
            {
                var payload = new { RefreshToken = refreshToken };
                using var resp = await client.PostAsJsonAsync("/api/AppUserAuth/auth_logout", payload);
                // Tidak masalah jika gagal; tetap lanjut clear session
            }
        }
        catch
        {
            // Abaikan error jaringan/endpoint; tetap clear session di bawah
        }

        // Bersihkan semua session lokal
        HttpContext.Session.Clear();

        // (Opsional) Hapus cookie auth lain jika ada
        // await HttpContext.SignOutAsync(); // jika pakai cookie auth

        return RedirectToPage("/Login");
    }
}

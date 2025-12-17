using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace sobat_backend.Helpers;

public static class SessionAuth
{
    /// Pakai di awal OnGet/OnPost. Return Redirect ke /Login jika belum login.
    public static IActionResult? EnsureLoggedIn(PageModel page)
    {
        var isLoggedIn = page.HttpContext.Session.GetString("IsLoggedIn");
        if (!string.Equals(isLoggedIn, "true", StringComparison.OrdinalIgnoreCase))
            return page.RedirectToPage("/Login");

        // optional: kirim nama ke View
        page.ViewData["UserName"] = page.HttpContext.Session.GetString("UserName");
        return null;
    }
}

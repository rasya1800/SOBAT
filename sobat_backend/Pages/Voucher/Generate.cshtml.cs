using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using System.Text.Json;

namespace sobat_backend.Pages.Voucher;

public class GenerateModel : PageModel
{
    private readonly AppDbContext _db;
    public GenerateModel(AppDbContext db) => _db = db;

    // values posted
    [BindProperty] public int? SelectedGroupId { get; set; }    // ID_ dari M_SOB_ITEM_GROUP
    [BindProperty] public int Quantity { get; set; } = 10000;   // @jmlh
    [BindProperty] public int Point { get; set; } = 0;          // @Point
    [BindProperty] public int UserCreate { get; set; } = 0;     // @usercreate

    // JSON dataset untuk isi dropdown di client
    public string ItemGroupsJson { get; set; } = "[]";

    public async Task OnGetAsync()
    {
        var list = await _db.M_SOB_ITEM_GROUP.AsNoTracking()
            .OrderBy(x => x.NAME_GROUP).ThenBy(x => x.GROUP_)
            .Select(x => new
            {
                id = x.ID_,
                nameGroup = x.NAME_GROUP ?? "",
                group_ = x.GROUP_ ?? "",
                prefixDisplay = (x.PREFIX ?? "") + (x.PREFIX_NO != null ? "-" + x.PREFIX_NO.Value.ToString("00") : "")
            })
            .ToListAsync();

        ItemGroupsJson = JsonSerializer.Serialize(list);
    }

    public async Task<IActionResult> OnPostAsync()
    {

        if (Quantity > 100_000)
            ModelState.AddModelError(nameof(Quantity), "Quantity maksimal 100rb.");


        if (Point <= 0)
            ModelState.AddModelError(nameof(Quantity), "Point tidak boleh 0.");

        if (SelectedGroupId is null || SelectedGroupId <= 0 || Quantity <= 0)
        {
            ModelState.AddModelError(string.Empty, "Pilih Group/Product yang valid dan isi Quantity > 0.");
        }

        if (!ModelState.IsValid)
        {
            await OnGetAsync(); // reload data dropdown
            return Page();
        }

        var userId = HttpContext.Session.GetInt32("appuseR_ID") ?? 0;
        // opsional: timeout lebih panjang karena insert banyak
        var oldTimeout = _db.Database.GetCommandTimeout();
        _db.Database.SetCommandTimeout(300);

        try
        {
            var p1 = new SqlParameter("@IDgroup", SelectedGroupId.Value);
            var p2 = new SqlParameter("@usercreate", userId);
            var p3 = new SqlParameter("@jmlh", Quantity);
            var p4 = new SqlParameter("@Point", Point);

            // panggil stored procedure
            await _db.Database.ExecuteSqlRawAsync(
                "EXEC dbo.SP_SOB_GENERATE_VOUCHER @IDgroup, @usercreate, @jmlh, @Point",
                p1, p2, p3, p4);

            TempData["Message"] = $"Generate sukses: {Quantity:N0} voucher untuk group #{SelectedGroupId}.";
            return RedirectToPage("/Voucher/Index");
        }
        finally
        {
            _db.Database.SetCommandTimeout(oldTimeout);
        }
    }
}

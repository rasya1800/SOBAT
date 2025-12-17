using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text;
using Microsoft.Data.SqlClient;
using sobat_backend.Data;

namespace sobat_backend.Pages.Vouchers;

public class ExportModel : PageModel
{
    private readonly AppDbContext _db;
    public ExportModel(AppDbContext db) => _db = db;

    [BindProperty(SupportsGet = true)] public string? IdGenerate { get; set; }

    // NEW: paging params
    [BindProperty(SupportsGet = true)] public int Page { get; set; } = 1;
    [BindProperty(SupportsGet = true)] public int PageSize { get; set; } = 25;

    public int Total { get; set; }
    public int Totalallvoucher { get; set; }
    public List<Row> Rows { get; set; } = new();

    public class Row
    {
        public string IdGenerate { get; set; } = "";
        public string Code { get; set; } = "";
        public bool IsUsed { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (string.IsNullOrWhiteSpace(IdGenerate))
            return RedirectToPage("/Voucher/Index");

        var query = _db.M_SOB_VOUCHER.AsNoTracking()
            .Where(v => v.ID_GENERATE == IdGenerate)
            .Select(v => new Row
            {
                IdGenerate = v.ID_GENERATE ?? "",
                Code = v.CODE_VOUCHER ?? "",
                IsUsed = v.ISUSED ?? false,
            })
            .Take(50);
        var totalvoucher = _db.M_SOB_VOUCHER.AsNoTracking()
            .Where(v => v.ID_GENERATE == IdGenerate)
            .Select(v => new Row
            {
                IdGenerate = v.ID_GENERATE ?? "",
                Code = v.CODE_VOUCHER ?? "",
                IsUsed = v.ISUSED ?? false,
            });


        Total = await query.CountAsync();
        Totalallvoucher = await totalvoucher.CountAsync();
        Rows = await query.ToListAsync();
        return Page();
    }

    // Download semua (bukan hanya halaman aktif)
    //public async Task<FileResult> OnGetDownloadAsync(string idGenerate)
    //{
    //    var rows = await _db.M_SOB_VOUCHER.AsNoTracking()
    //        .Where(v => v.ID_GENERATE == idGenerate)
    //        .OrderBy(v => v.ID_VOUCHER)
    //        .Select(v => new { v.ID_GENERATE, v.CODE_VOUCHER, v.ISUSED })
    //        .ToListAsync();

    //    var sb = new System.Text.StringBuilder();
    //    sb.AppendLine("Generate ID,Voucher Code,IsUsed");
    //    foreach (var r in rows)
    //    {
    //        string esc(string? s) => s == null ? "" : "\"" + s.Replace("\"", "\"\"") + "\"";
    //        sb.AppendLine($"{esc(r.ID_GENERATE)},{esc(r.CODE_VOUCHER)},{(r.ISUSED ?? false ? 1 : 0)}");
    //    }

    //    var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
    //    return File(bytes, "text/csv", $"voucher_{idGenerate}.csv");
    //}

    public async Task<IActionResult> OnGetDownloadAsync(string idGenerate, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idGenerate))
            return BadRequest("idGenerate required.");

        // Set header download
        Response.Headers.ContentType = "text/csv; charset=utf-8";
        Response.Headers.ContentDisposition = $"attachment; filename=voucher_{idGenerate}.csv";

        // Optional: flush bertahap agar mulai mengunduh lebih cepat (Kestrel)
        // await HttpContext.Response.StartAsync(ct);

        await using var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open) await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
        SELECT ID_GENERATE, CODE_VOUCHER, ISUSED
        FROM dbo.M_SOB_VOUCHER WITH (NOLOCK)
        WHERE ID_GENERATE = @id";
        var p = cmd.CreateParameter();
        p.ParameterName = "@id";
        p.Value = idGenerate;
        cmd.Parameters.Add(p);

        // SequentialAccess = stream kolom besar tanpa buffer penuh
        await using var reader = await cmd.ExecuteReaderAsync(CommandBehavior.SequentialAccess, ct);

        // Tulis CSV langsung ke body
        await using var writer = new StreamWriter(Response.Body, new UTF8Encoding(false), bufferSize: 1 << 16, leaveOpen: true);

        // Header
        await writer.WriteLineAsync("Generate ID,Voucher Code,IsUsed");

        static string CsvEsc(string? s)
            => s is null ? "" : $"\"{s.Replace("\"", "\"\"")}\"";

        while (await reader.ReadAsync(ct))
        {
            var idgen = reader.IsDBNull(0) ? "" : reader.GetString(0);
            var code = reader.IsDBNull(1) ? "" : reader.GetString(1);
            var used = (!reader.IsDBNull(2) && reader.GetBoolean(2)) ? "1" : "0";

            await writer.WriteLineAsync($"{CsvEsc(idgen)},{CsvEsc(code)},{used}");
            // flush berkala jika mau progress cepat untuk file sangat besar:
            // if ((reader.RecordsAffected % 5000) == 0) await writer.FlushAsync();
        }

        await writer.FlushAsync();
        return new EmptyResult();
    }
}

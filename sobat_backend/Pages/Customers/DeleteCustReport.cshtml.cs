using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using System.Text;

namespace sobat_backend.Pages.Customers
{
    public class DeleteCustReportModel : PageModel
    {
        private readonly AppDbContext _db;
        public DeleteCustReportModel(AppDbContext db) => _db = db;

        // Data utama
        public List<M_SOB_DELETE_CUST> DeletedCustomers { get; set; } = new();

        // Filter properties
        [BindProperty(SupportsGet = true)]
        public string? Q { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool OnlyActive { get; set; }

        [BindProperty(SupportsGet = true)]
        public int Page { get; set; } = 1;

        [BindProperty(SupportsGet = true)]
        public int PageSize { get; set; } = 20;

        public int TotalRows { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalRows / PageSize);

        public async Task OnGetAsync()
        {
            var query = _db.M_SOB_DELETE_CUST.AsQueryable();

            // Filter aktif
            if (OnlyActive)
                query = query.Where(x => x.ISACTIVE == true);

            // Pencarian
            if (!string.IsNullOrWhiteSpace(Q))
            {
                var key = Q.ToLower();
                query = query.Where(x =>
                    (x.NAMA ?? "").ToLower().Contains(key) ||
                    (x.EMAIL ?? "").ToLower().Contains(key) ||
                    (x.PROVINSI ?? "").ToLower().Contains(key) ||
                    (x.KOTA ?? "").ToLower().Contains(key) ||
                    (x.DELETE_REASON ?? "").ToLower().Contains(key)
                );
            }

            // Hitung total & ambil data page
            TotalRows = await query.CountAsync();

            DeletedCustomers = await query
                .OrderByDescending(x => x.DELETED_AT)
                .Skip((Page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();
        }

        public async Task<FileResult> OnGetExportCsv()
        {
            var query = _db.M_SOB_DELETE_CUST.AsQueryable();

            if (!string.IsNullOrWhiteSpace(Q))
            {
                var key = Q.ToLower();
                query = query.Where(x =>
                    (x.NAMA ?? "").ToLower().Contains(key) ||
                    (x.EMAIL ?? "").ToLower().Contains(key) ||
                    (x.PROVINSI ?? "").ToLower().Contains(key) ||
                    (x.KOTA ?? "").ToLower().Contains(key)
                );
            }

            var data = await query.OrderByDescending(x => x.DELETED_AT).ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("ID_CUST,NAMA,EMAIL,PROFESI,PROVINSI,KOTA,DELETED_AT,DELETED_BY,DELETE_REASON");

            foreach (var c in data)
            {
                sb.AppendLine($"{c.ID_CUST},\"{c.NAMA}\",\"{c.EMAIL}\",{c.PROFESI},{c.PROVINSI},{c.KOTA},{c.DELETED_AT:yyyy-MM-dd HH:mm},{c.DELETED_BY},\"{c.DELETE_REASON}\"");
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/csv", $"DeleteCustomer_{DateTime.Now:yyyyMMddHHmm}.csv");
        }
    }
}

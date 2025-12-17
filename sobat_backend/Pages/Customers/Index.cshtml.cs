using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Dtos;
using sobat_backend.Helpers;
using sobat_backend.Models;
using System.Text.Json;

namespace sobat_backend.Pages.Customers
{
    public class IndexModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IDataProtector _protector;

        public IndexModel(AppDbContext db, IDataProtectionProvider dp)
        {
            _db = db;
            _protector = dp.CreateProtector("route-id-protector.customers");
        }

        // Filter/Sort/Paging
        [BindProperty(SupportsGet = true)] public string? Q { get; set; }
        [BindProperty(SupportsGet = true)] public bool? IsActive { get; set; }
        [BindProperty(SupportsGet = true)] public string SortBy { get; set; } = "lastupdate"; // name|city|provinsi|lastupdate|id
        [BindProperty(SupportsGet = true)] public string SortDir { get; set; } = "desc"; // asc|desc

        // Page and page size for pagination
        [BindProperty(SupportsGet = true)] public int PageNo { get; set; } = 1;
        [BindProperty(SupportsGet = true)] public int PageSize { get; set; } = 20;

        // Properties for the result set and total count
        public int Total { get; set; }
        public List<Row> Rows { get; set; } = new();

        public class Row
        {
            public int Id { get; set; } // ID_CUST
            public string? Nama { get; set; }
            public string? Email { get; set; }
            public string? NoHp { get; set; } // From OTP
            public string? Kota { get; set; }
            public string? Provinsi { get; set; }
            public bool? IsActive { get; set; }
            public bool? IsBlock { get; set; }
            public DateTime? LastUpdate { get; set; }
            public int TotalPoint { get; set; } // 🔹 Tambahan baru
            public string Token { get; set; } = ""; // Encrypted Token
        }
        private async Task<int> GetTotalPointAsync(int idCust)
        {
            int totalPoint = 0;

            var result = await _db.Database
                .SqlQueryRaw<SP_SOB_CEK_POINT_CUSTOMER>("EXEC SP_SOB_CEK_POINT_CUSTOMER @p0", idCust)
                .ToListAsync();

            if (result.Any())
                totalPoint = result.First().Point; // ⬅️ ambil kolom Point

            return totalPoint;
        }
        public async Task<IActionResult> OnGetAsync()
        {
            // Ensure user is logged in
            if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

            // Ensure valid PageNo and PageSize
            PageNo = Math.Max(1, PageNo);
            PageSize = Math.Clamp(PageSize, 1, 200);

            //// Base query (left join to OTP table)
            //var query = from c in _db.Set<M_SOB_CUST>().AsNoTracking()
            //            join o in _db.Set<M_SOB_CUST_OTP>().AsNoTracking() on c.ID_CUST_OTP equals o.ID_CUST_OTP into otpJoin
            //            from o in otpJoin.DefaultIfEmpty()
            //            select new Row
            //            {
            //                Id = c.ID_CUST,
            //                Nama = c.NAMA,
            //                Email = c.EMAIL,
            //                NoHp = o != null ? o.NO_HP : null,
            //                Kota = c.KOTA,
            //                Provinsi = c.PROVINSI,
            //                IsActive = c.ISACTIVE,
            //                IsBlock = o != null ? o.ISBLOCKED : (bool?)null, // Prevent NRE when o is null
            //                LastUpdate = c.LASTUPDATE
            //            };
            // 1️⃣ Ambil data dasar (tanpa decrypt dulu)
            var baseQuery = await (
                from c in _db.M_SOB_CUST.AsNoTracking()
                join o in _db.M_SOB_CUST_OTP.AsNoTracking()
                    on c.ID_CUST_OTP equals o.ID_CUST_OTP into otpJoin
                from o in otpJoin.DefaultIfEmpty()
                select new
                {
                    c.ID_CUST,
                    c.CONTENT_ENCRYPT,
                    c.ISACTIVE,
                    c.LASTUPDATE,
                    NoHp = o != null ? o.NO_HP : null,
                    IsBlock = o != null ? o.ISBLOCKED : (bool?)null
                }
            ).ToListAsync();

            // 2️⃣ Decrypt setiap baris
            var rowsDecrypted = new List<Row>();
            foreach (var c in baseQuery)
            {
                string? nama = null, email = null, kota = null, provinsi = null;

                if (!string.IsNullOrWhiteSpace(c.CONTENT_ENCRYPT))
                {
                    try
                    {
                        var json = Encryptor.Decrypt(c.CONTENT_ENCRYPT);
                        var profile = JsonSerializer.Deserialize<ProfileResponseDto>(json);
                        nama = profile?.NAMA;
                        email = profile?.EMAIL;
                        kota = profile?.KOTA;
                        provinsi = profile?.PROVINSI;
                    }
                    catch
                    {
                        // fallback kosong, tidak crash kalau decrypt gagal
                    }
                }

                rowsDecrypted.Add(new Row
                {
                    Id = c.ID_CUST,
                    Nama = nama,
                    Email = email,
                    NoHp = c.NoHp,
                    Kota = kota,
                    Provinsi = provinsi,
                    IsActive = c.ISACTIVE,
                    IsBlock = c.IsBlock,
                    LastUpdate = c.LASTUPDATE,
                    TotalPoint = await GetTotalPointAsync(c.ID_CUST)
                });
            }

            // 3️⃣ Apply filter pencarian
            var query = rowsDecrypted.AsQueryable();
            if (!string.IsNullOrWhiteSpace(Q))
            {
                var term = Q.Trim().ToLower();
                query = query.Where(x =>
                    (x.Nama ?? "").ToLower().Contains(term) ||
                    (x.Email ?? "").ToLower().Contains(term) ||
                    (x.NoHp ?? "").ToLower().Contains(term) ||
                    (x.Kota ?? "").ToLower().Contains(term) ||
                    (x.Provinsi ?? "").ToLower().Contains(term));
            }

            if (IsActive.HasValue)
                query = query.Where(x => (x.IsActive ?? false) == IsActive.Value);

            // 4️⃣ Sorting
            bool desc = SortDir.Equals("desc", StringComparison.OrdinalIgnoreCase);
            query = (SortBy ?? "lastupdate").ToLower() switch
            {
                "name" => desc ? query.OrderByDescending(x => x.Nama) : query.OrderBy(x => x.Nama),
                "city" => desc ? query.OrderByDescending(x => x.Kota) : query.OrderBy(x => x.Kota),
                "provinsi" => desc ? query.OrderByDescending(x => x.Provinsi) : query.OrderBy(x => x.Provinsi),
                "lastupdate" => desc ? query.OrderByDescending(x => x.LastUpdate) : query.OrderBy(x => x.LastUpdate),
                _ => desc ? query.OrderByDescending(x => x.Id) : query.OrderBy(x => x.Id)
            };

            Total = query.Count();
            Rows = query.Skip((PageNo - 1) * PageSize)
                        .Take(PageSize)
                        .ToList();

            // Get the total number of records
            //Total = await query.CountAsync();

            //// Pagination: Skip and take based on current page and page size
            //Rows = await query.Skip((PageNo - 1) * PageSize)
            //                  .Take(PageSize)
            //                  .ToListAsync();

            // Protect each row with a token for secure editing
            foreach (var row in Rows)
            {
                row.Token = _protector.Protect(row.Id.ToString()); // Encrypt Id into Token
            }

            return Page();
        }
    
    [ValidateAntiForgeryToken]
        public IActionResult OnPostGoEdit(string token)
        {
            if (SessionAuth.EnsureLoggedIn(this) is IActionResult r) return r;

            // simpan token di session lalu redirect ke Edit tanpa parameter
            HttpContext.Session.SetString("cust_edit_token", token);
            return RedirectToPage("./Editadd");
        }
    }
}

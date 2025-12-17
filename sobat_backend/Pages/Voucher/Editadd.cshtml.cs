using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;
using System.ComponentModel.DataAnnotations;

namespace sobat_backend.Pages.Vouchers;

public class EditaddModel : PageModel
{
    private readonly AppDbContext _db;
    public EditaddModel(AppDbContext db) => _db = db;

    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; } // null/0 => Add

    [BindProperty]
    public Vm Input { get; set; } = new();

    public class Vm
    {
        public int Id { get; set; } // 0 = Add
        [Required, Display(Name = "Code Voucher")] public string Code { get; set; } = default!;
        public int? Poin { get; set; }
        public bool? IsUsed { get; set; } = false;
        public int? CreateBy { get; set; }
        public DateTime? CreateDate { get; set; }
        public int? RedeemBy { get; set; }
        public DateTime? RedeemDate { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!Id.HasValue || Id.Value == 0)
        {
            Input = new Vm
            {
                Id = 0,
                IsUsed = false,
                CreateDate = DateTime.Now
            };
            return Page();
        }

        var v = await _db.Set<M_SOB_VOUCHER>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.ID_VOUCHER == Id.Value);
        if (v == null) return NotFound();

        Input = new Vm
        {
            Id = v.ID_VOUCHER,
            Code = v.CODE_VOUCHER,
            Poin = v.POIN,
            IsUsed = v.ISUSED,
            CreateBy = v.CREATE_BY,
            CreateDate = v.CREATE_DATE,
            RedeemBy = v.REDEEM_BY,
            RedeemDate = v.REDEEM_DATE
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        Input.IsUsed ??= false;

        if (Input.Id == 0)
        {
            var entity = new M_SOB_VOUCHER
            {
                CODE_VOUCHER = Input.Code.Trim(),
                POIN = Input.Poin,
                ISUSED = Input.IsUsed,
                CREATE_BY = Input.CreateBy,
                CREATE_DATE = Input.CreateDate ?? DateTime.Now,
                REDEEM_BY = Input.RedeemBy,
                REDEEM_DATE = Input.RedeemDate
            };

            // Jika diset Used saat create tapi belum ada RedeemDate → isi sekarang
            if (entity.ISUSED == true && entity.REDEEM_DATE is null)
                entity.REDEEM_DATE = DateTime.Now;

            _db.Add(entity);
            await _db.SaveChangesAsync();
        }
        else
        {
            var entity = await _db.Set<M_SOB_VOUCHER>()
                .FirstOrDefaultAsync(x => x.ID_VOUCHER == Input.Id);
            if (entity == null) return NotFound();

            entity.CODE_VOUCHER = Input.Code.Trim();
            entity.POIN = Input.Poin;
            entity.ISUSED = Input.IsUsed;
            entity.CREATE_BY = Input.CreateBy;
            entity.CREATE_DATE = Input.CreateDate;
            entity.REDEEM_BY = Input.RedeemBy;
            entity.REDEEM_DATE = Input.RedeemDate;

            // Auto-set RedeemDate jika status menjadi Used tanpa tanggal
            if (entity.ISUSED == true && entity.REDEEM_DATE is null)
                entity.REDEEM_DATE = DateTime.Now;

            // Jika di-unuse, kosongkan data redeem (opsional; hapus blok ini kalau tidak diinginkan)
            if (entity.ISUSED == false)
            {
                entity.REDEEM_BY = null;
                entity.REDEEM_DATE = null;
            }

            await _db.SaveChangesAsync();
        }

        return RedirectToPage("./Index");
    }
}

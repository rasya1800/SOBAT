using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;

namespace sobat_backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // wajib Bearer token


    public class VoucherController : ControllerBase
    {
        private readonly AppDbContext _db;
        public VoucherController(AppDbContext db) => _db = db;

        public record RedeemRequest(string Code, int? CustomerId);
        public record RedeemResponse(bool Success, string Message, int? Points = null, int? VoucherId = null);

        /// <summary>
        /// Redeem voucher dengan memanggil SP_SOB_INS_TRANSACTION_HIST
        /// Body: { "code": "QRxxxx", "customerId": 3 }
        /// </summary>
        [HttpPost("redeem")]
        public async Task<ActionResult<RedeemResponse>> Redeem([FromBody] RedeemRequest req)
        {
            var code = (req.Code ?? string.Empty).Trim();
            //if (string.IsNullOrEmpty(code))
            //    return Ok(new RedeemResponse(false, "Kode voucher wajib diisi."));

            // 1) Cari voucher by code untuk dapat ID_VOUCHER & POIN
            var v = await _db.M_SOB_VOUCHER.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.CODE_VOUCHER == code);

       
            var idCust = req.CustomerId ?? 0;

            await using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                // 2) Jalankan SP:
                //    SP_SOB_INS_TRANSACTION_HIST
                //    (@ID_CUST, @POINT, @DIREC, @SOURCE_, @ID_VOUCHER, @CREATE_BY)
                var results = await _db.SP_SOB_INS_TRANSACTION_HIST.FromSqlInterpolated($@"
                    EXEC dbo.SP_SOB_INS_TRANSACTION_HIST
                        @ID_CUST={idCust},
                        @DIREC={"+"},
                        @SOURCE_={"Voucher"},
                        @ID_VOUCHER={v.ID_VOUCHER},
                        @CREATE_BY={idCust}
                    ").ToListAsync();

                var ket = results.FirstOrDefault()?.Keterangan?.Trim() ?? string.Empty;


                // 3) Putuskan hasil berdasar 'Keterangan' dari SP
                if (ket.Equals("Ok", StringComparison.OrdinalIgnoreCase))
                {
                    await tx.CommitAsync();
                    return Ok(new RedeemResponse(true, ket, v.ID_VOUCHER));
                } else
                {
                    await tx.CommitAsync();
                    return Ok(new RedeemResponse(false, ket, v.ID_VOUCHER));
                }

                //await tx.RollbackAsync();

                //if (ket.Contains("Voucher sudah pernah discan", StringComparison.OrdinalIgnoreCase))
                //    return Ok(new RedeemResponse(false, "Voucher sudah pernah diredeem.", points, v.ID_VOUCHER));

                //if (ket.Contains("Customer belum terdaftar", StringComparison.OrdinalIgnoreCase))
                //    return Ok(new RedeemResponse(false, "Customer belum terdaftar."));

                //if (ket.Contains("Hanya Transaksi Voucher", StringComparison.OrdinalIgnoreCase))
                //    return Ok(new RedeemResponse(false, "Hanya transaksi Voucher yang dapat diproses."));

                //return Ok(new RedeemResponse(false, string.IsNullOrWhiteSpace(ket) ? "Gagal Proses." : ket));
            }
            catch
            {
                await tx.RollbackAsync();
                return Ok(new RedeemResponse(false, "Gagal Proses"));
                throw;
            }
        }

        /// <summary>
        /// Cek status voucher berdasarkan code (opsional)
        /// </summary>
        [HttpGet("status/{code}")]
        public async Task<IActionResult> Status(string code)
        {
            var row = await _db.M_SOB_VOUCHER.AsNoTracking()
                .FirstOrDefaultAsync(x => x.CODE_VOUCHER == code);

            if (row == null)
                return Ok(new { success = false, message = "Kode voucher tidak ditemukan." });

            return Ok(new
            {
                success = true,
                isUsed = row.ISUSED == true,
                points = row.POIN,
                redeemBy = row.REDEEM_BY,
                redeemDate = row.REDEEM_DATE
            });
        }
    }
}

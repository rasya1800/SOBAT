using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Helpers;
using sobat_backend.Models;

namespace sobat_backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // wajib Bearer token

    public class ProductController : ControllerBase
    {

        private readonly AppDbContext _db;
        public ProductController(AppDbContext db) => _db = db;

        /// <summary>
        /// GET api/Product/list?code=abc
        /// </summary>
        [HttpGet("list")]
        public async Task<IActionResult> listprod([FromQuery] string? code)
        {
            var q = _db.M_SOB_KATALOG.AsNoTracking().AsQueryable();


            q = q.Where(x => x.STATUS == true);

            if (!string.IsNullOrWhiteSpace(code))
            {
                var term = code.Trim();
                //q = q.Where(x =>
                //    x.NAME_PRODUCT.Contains(term) ||
                //    (x.LINK_PRODUCT ?? "").Contains(term));
                // atau case-insensitive (kalau mau):
                 q = q.Where(x =>
                     EF.Functions.Like(x.NAME_PRODUCT, $"%{term}%"));
            }

            var items = await q
            .OrderBy(x => x.NAME_PRODUCT)
            .ThenBy(x => x.NAME_PRODUCT)
            .Select(x => new
            {
                id = x.ID_,
                nameProduct = x.NAME_PRODUCT,
                linkProduct = x.LINK_PRODUCT,
                imageBase64 = x.IMAGE_ != null ? Convert.ToBase64String(x.IMAGE_) : null,
                description = x.DESCRIPTION,
                status = x.STATUS,
                userUpdate = x.USERUPDATE,                 // sekarang int?
                lastUpdate = x.LASTUPDATE
            })
            .ToListAsync();

            return Ok(new
            {
                success = true,
                message = "OK",
                total = items.Count,
                data = items
            });
        }

        [HttpPost("add")]
        public async Task<IActionResult> AddProduct([FromBody] ProductCatalogDto dto)
        {
            var prod = new M_SOB_KATALOG
            {
                NAME_PRODUCT = dto.NameProduct,
                LINK_PRODUCT = dto.LinkProduct,
                DESCRIPTION = dto.Description,
                STATUS = dto.Status,
                USERUPDATE = dto.UserUpdate,
                LASTUPDATE = DateTime.Now,
                IMAGE_ = string.IsNullOrEmpty(dto.ImageBase64)
                         ? null
                         : Convert.FromBase64String(dto.ImageBase64) // ⬅️ simpan sebagai byte[]
            };

            _db.M_SOB_KATALOG.Add(prod);
            await _db.SaveChangesAsync();

            return Ok(new { success = true, message = "Produk berhasil ditambahkan" });
        }

        // POST: /api/Product/{id}/image/base64
        [HttpPost("{id:int}/image/base64")]
        public async Task<IActionResult> UploadImageBase64(int id, [FromBody] Base64ImageDto dto)
        {
            var prod = await _db.M_SOB_KATALOG.FirstOrDefaultAsync(x => x.ID_ == id);
            if (prod == null) return NotFound(new { success = false, message = "Produk tidak ditemukan." });

            var bytes = ImageHelpers.ParseBase64ToBytes(dto.ImageBase64);
            if (bytes == null) return BadRequest(new { success = false, message = "Base64 tidak valid." });

            prod.IMAGE_ = bytes;
            if (dto.Description != null) prod.DESCRIPTION = dto.Description;
            if (dto.LinkProduct != null) prod.LINK_PRODUCT = dto.LinkProduct;
            if (dto.Status.HasValue) prod.STATUS = dto.Status.Value;
            if (dto.UserUpdate.HasValue) prod.USERUPDATE = dto.UserUpdate.Value;
            prod.LASTUPDATE = DateTime.Now;

            await _db.SaveChangesAsync();

            // balikan base64 lagi hanya untuk konfirmasi/preview
            var base64 = Convert.ToBase64String(prod.IMAGE_!);
            return Ok(new
            {
                success = true,
                message = "Gambar disimpan.",
                data = new
                {
                    id = prod.ID_,
                    imageBase64 = base64,
                    description = prod.DESCRIPTION,
                    linkProduct = prod.LINK_PRODUCT,
                    status = prod.STATUS,
                    lastUpdate = prod.LASTUPDATE
                }
            });
        }

        // POST: /api/Product/{id}/image
        // form-data: file=<binary>, description (opsional), linkProduct (opsional), status (opsional true/false), userUpdate (opsional)
        [HttpPost("{id:int}/image")]
        [DisableRequestSizeLimit] // biar gak keblok max size default
        public async Task<IActionResult> UploadImageFile(
            int id,
            IFormFile? file,
            [FromForm] string? description,
            [FromForm] string? linkProduct,
            [FromForm] bool? status,
            [FromForm] int? userUpdate)
        {
            var prod = await _db.M_SOB_KATALOG.FirstOrDefaultAsync(x => x.ID_ == id);
            if (prod == null) return NotFound(new { success = false, message = "Produk tidak ditemukan." });

            if (file == null || file.Length == 0)
                return BadRequest(new { success = false, message = "File gambar tidak ada." });

            // baca stream → byte[]
            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            var bytes = ms.ToArray();

            // validasi ringan: ukuran / mime (opsional)
            if (bytes.Length > 10 * 1024 * 1024) // > 10MB
                return BadRequest(new { success = false, message = "Ukuran gambar terlalu besar." });

            prod.IMAGE_ = bytes;
            if (!string.IsNullOrWhiteSpace(description)) prod.DESCRIPTION = description;
            if (!string.IsNullOrWhiteSpace(linkProduct)) prod.LINK_PRODUCT = linkProduct;
            if (status.HasValue) prod.STATUS = status.Value;
            if (userUpdate.HasValue) prod.USERUPDATE = userUpdate.Value;
            prod.LASTUPDATE = DateTime.Now;

            await _db.SaveChangesAsync();

            var base64 = Convert.ToBase64String(prod.IMAGE_!);
            return Ok(new
            {
                success = true,
                message = "Gambar disimpan.",
                data = new
                {
                    id = prod.ID_,
                    imageBase64 = base64,
                    description = prod.DESCRIPTION,
                    linkProduct = prod.LINK_PRODUCT,
                    status = prod.STATUS,
                    lastUpdate = prod.LASTUPDATE
                }
            });
        }

    }
}

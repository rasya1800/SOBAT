// Controllers/ImagesController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Helpers;
using sobat_backend.Models;

namespace sobat_backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ImageController : ControllerBase
    {
        private readonly AppDbContext _db;
        public ImageController(AppDbContext db) => _db = db;

        // GET: /api/images/list?type=banner&onlyActive=true
        [HttpGet("list")]
        public async Task<IActionResult> List([FromQuery] ImageListQuery q)
        {
            var now = q.Now ?? DateTime.UtcNow;
            var query = _db.M_SOB_IMAGES.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(q.Type))
            {
                var t = q.Type.Trim();
                query = query.Where(x => x.TYPE_ != null && x.TYPE_!.Contains(t));
            }

            if (q.OnlyActive == true)
            {
                query = query.Where(x =>
                    (x.START_DATE == null || x.START_DATE <= now) &&
                    (x.END_DATE == null || x.END_DATE >= now));
            }

            var items = await query
                .OrderBy(x => x.NO_URUT)
              .Select(x => new
              {
                  id = x.ID_,
                  title = x.TITLE_IMAGE,
                  description = x.DESC_IMAGE,
                  type = x.TYPE_,
                  startDate = x.START_DATE,
                  endDate = x.END_DATE,
                  userUpdate = x.USERUPDATE,
                  lastUpdate = x.LASTUPDATE,
                  imageBase64 = x.IMAGES != null ? Convert.ToBase64String(x.IMAGES) : null,
                  nourut = x.NO_URUT
              }).ToListAsync();

            return Ok(new { success = true, data = items });
        }

        // GET: /api/images/{id}
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetOne(int id)
        {
            var x = await _db.M_SOB_IMAGES.AsNoTracking().FirstOrDefaultAsync(i => i.ID_ == id);
            if (x == null) return NotFound(new { success = false, message = "Not found" });

            return Ok(new
            {
                success = true,
                data = new
                {
                    id = x.ID_,
                    title = x.TITLE_IMAGE,
                    description = x.DESC_IMAGE,
                    type = x.TYPE_,
                    startDate = x.START_DATE,
                    endDate = x.END_DATE,
                    userUpdate = x.USERUPDATE,
                    lastUpdate = x.LASTUPDATE,
                    imageBase64 = x.IMAGES != null ? Convert.ToBase64String(x.IMAGES) : null,
                    nourut = x.NO_URUT
                }
            });
        }

        // POST: /api/images/add
        // Body: { imageBase64: "...", title, description, type, startDate, endDate, userUpdate }
        [HttpPost("add")]
        public async Task<IActionResult> Add([FromBody] ImageCreateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.ImageBase64))
                return BadRequest(new { success = false, message = "ImageBase64 wajib diisi." });

            var bytes = ImageHelpers.ParseBase64ToBytes(dto.ImageBase64);
            if (bytes == null)
                return BadRequest(new { success = false, message = "Base64 tidak valid." });

            var entity = new M_SOB_IMAGES
            {
                IMAGES = bytes,
                TITLE_IMAGE = dto.Title,
                DESC_IMAGE = dto.Description,
                TYPE_ = dto.Type,
                START_DATE = dto.StartDate,
                END_DATE = dto.EndDate,
                USERUPDATE = dto.UserUpdate,
                LASTUPDATE = DateTime.Now,
                NO_URUT = dto.nourut
            };

            _db.M_SOB_IMAGES.Add(entity);
            await _db.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = "Image created.",
                data = new { id = entity.ID_ }
            });
        }


        // Controllers/ImagesController.cs (tambahkan di controller yang sama)

    [HttpPost("add-file")]
    [RequestSizeLimit(20 * 1024 * 1024)] // 20 MB (optional; atur sesuai kebutuhan)
    public async Task<IActionResult> AddFile(
    [FromForm] ImageFormDto form,
    IFormFile? file)
    {
        // validasi file
        if (file == null || file.Length == 0)
            return BadRequest(new { success = false, message = "File gambar tidak ada." });

        // validasi tipe mime sederhana (optional, bisa tambah daftar allowlist)
        var allowed = new[] { "image/png", "image/jpeg", "image/jpg", "image/webp", "image/svg+xml" };
        if (!allowed.Contains(file.ContentType.ToLowerInvariant()))
            return BadRequest(new { success = false, message = $"Tipe file tidak didukung: {file.ContentType}" });

        // validasi ukuran (misal max 10MB)
        if (file.Length > 10 * 1024 * 1024)
            return BadRequest(new { success = false, message = "Ukuran gambar terlalu besar." });

        // baca stream → byte[]
        byte[] bytes;
        using (var ms = new MemoryStream())
        {
            await file.CopyToAsync(ms);
            bytes = ms.ToArray();
        }

        // simpan ke DB
        var entity = new M_SOB_IMAGES
        {
            IMAGES = bytes,
            TITLE_IMAGE = form.Title,
            DESC_IMAGE = form.Description,
            TYPE_ = form.Type,
            START_DATE = form.StartDate,
            END_DATE = form.EndDate,
            USERUPDATE = form.UserUpdate,
            LASTUPDATE = DateTime.Now
        };

        _db.M_SOB_IMAGES.Add(entity);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Image created.",
            data = new
            {
                id = entity.ID_,
                title = entity.TITLE_IMAGE,
                type = entity.TYPE_
            }
        });
    }

    }
}

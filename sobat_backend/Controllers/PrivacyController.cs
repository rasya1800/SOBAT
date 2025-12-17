// Controllers/PrivacyController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Dtos;
using sobat_backend.Models;
using sobat_backend.Pages;

namespace sobat_backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // wajib Bearer token

    public class PrivacyController : ControllerBase
    {
        private readonly AppDbContext _db;
        public PrivacyController(AppDbContext db) => _db = db;

        // GET: /api/Privacy/list?OnlyActive=true&Search=kata
        [HttpGet("list")]
        public async Task<IActionResult> List()
        {
            var query = _db.M_SOB_PRIVACY.AsNoTracking().AsQueryable();

            //if (!string.IsNullOrWhiteSpace(q.Search))
            //{
            //    var s = q.Search.Trim();
            //    query = query.Where(x =>
            //        (x.TITLE_TNC ?? "").Contains(s) ||
            //        (x.DESC_TNC ?? "").Contains(s));
            //}

            var items = await query
                .OrderBy(x => x.NO_URUT)
                .Where(x => x.ISACTIVE == true)
                .Select(x => new
                {
                    id = x.ID_,
                    title = x.TITLE_TNC,
                    desc = x.DESC_TNC,
                    isActive = x.ISACTIVE ?? false,
                    userUpdate = x.USERUPDATE,
                    lastUpdate = x.LASTUPDATE,
                    nourut = x.NO_URUT
                })
                .ToListAsync();

            return Ok(new PrivacyApiResponse { Success = true, Data = items });
        }

        // GET: /api/Privacy/get/5
        [HttpGet("get/{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var x = await _db.M_SOB_PRIVACY.AsNoTracking()
                .FirstOrDefaultAsync(e => e.ID_ == id);

            if (x == null)
                return NotFound(new PrivacyApiResponse { Success = false, Code = "NOT_FOUND", Message = "Data tidak ditemukan." });

            return Ok(new PrivacyApiResponse
            {
                Success = true,
                Data = new
                {
                    id = x.ID_,
                    title = x.TITLE_TNC,
                    desc = x.DESC_TNC,
                    isActive = x.ISACTIVE ?? false,
                    userUpdate = x.USERUPDATE,
                    lastUpdate = x.LASTUPDATE,
                    nourut = x.NO_URUT
                }
            });
        }

        // POST: /api/Privacy/add
        [HttpPost("add")]
        public async Task<IActionResult> Add([FromBody] PrivacyCreateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                return BadRequest(new PrivacyApiResponse { Success = false, Code = "TITLE_REQUIRED", Message = "Judul wajib diisi." });

            var now = DateTime.UtcNow;
            var row = new M_SOB_PRIVACY
            {
                TITLE_TNC = dto.Title?.Trim(),
                DESC_TNC = dto.Desc,                 // simpan HTML apa adanya
                ISACTIVE = dto.IsActive,
                USERUPDATE = dto.UserUpdate,
                LASTUPDATE = now,
                NO_URUT = dto.NoUrut ?? 0
            };

            _db.M_SOB_PRIVACY.Add(row);
            await _db.SaveChangesAsync();

            return Ok(new PrivacyApiResponse { Success = true, Message = "Berhasil menambahkan.", Data = new { id = row.ID_ } });
        }

        // PUT: /api/Privacy/update/5
        [HttpPut("update/{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] PrivacyUpdateDto dto)
        {
            var row = await _db.M_SOB_PRIVACY.FirstOrDefaultAsync(x => x.ID_ == id);
            if (row == null)
                return NotFound(new PrivacyApiResponse { Success = false, Code = "NOT_FOUND", Message = "Data tidak ditemukan." });

            if (dto.Title != null) row.TITLE_TNC = dto.Title.Trim();
            if (dto.Desc != null) row.DESC_TNC = dto.Desc;
            if (dto.IsActive.HasValue) row.ISACTIVE = dto.IsActive.Value;
            if (dto.UserUpdate.HasValue) row.USERUPDATE = dto.UserUpdate.Value;
            if (dto.NoUrut.HasValue) row.NO_URUT = dto.NoUrut.Value;

            row.LASTUPDATE = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return Ok(new PrivacyApiResponse { Success = true, Message = "Berhasil mengubah.", Data = new { id = row.ID_ } });
        }

        // DELETE: /api/Privacy/delete/5
        //[HttpDelete("delete/{id:int}")]
        //public async Task<IActionResult> Delete(int id)
        //{
        //    var row = await _db.M_SOB_PRIVACY.FirstOrDefaultAsync(x => x.ID_ == id);
        //    if (row == null)
        //        return NotFound(new PrivacyApiResponse { Success = false, Code = "NOT_FOUND", Message = "Data tidak ditemukan." });

        //    _db.M_SOB_PRIVACY.Remove(row);
        //    await _db.SaveChangesAsync();

        //    return Ok(new PrivacyApiResponse { Success = true, Message = "Berhasil menghapus." });
        //}
    }
}

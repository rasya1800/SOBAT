using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Dtos;
using sobat_backend.Models;
using Microsoft.AspNetCore.Authorization;

namespace sobat_backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // wajib Bearer token
    public class FAQController : ControllerBase
    {
        private readonly AppDbContext _db;
        public FAQController(AppDbContext db) => _db = db;

        // GET: /api/FAQ/list?q=...&onlyActive=true&limit=1000
        [HttpGet("list")]
        public async Task<IActionResult> List()
        {

            var query = _db.M_SOB_FAQ.AsNoTracking().AsQueryable();
           
            var items = await query
                .OrderBy(x => x.NO_URUT)
                .Where(x => x.ISACTIVE == true)
                .Select(x => new {
                    id = x.ID_,
                    question = x.QUESTION,
                    answer = x.ANSWER,
                    isActive = x.ISACTIVE ?? false,
                    userUpdate = x.USERUPDATE,
                    lastUpdate = x.LASTUPDATE,
                    nourut = x.NO_URUT
                })
                .ToListAsync();

            return Ok(new { success = true, data = items });
        }

        // GET: /api/FAQ/{id}
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var x = await _db.M_SOB_FAQ.AsNoTracking().FirstOrDefaultAsync(a => a.ID_ == id);
            if (x == null)
                return NotFound(new { success = false, message = "FAQ tidak ditemukan." });

            return Ok(new
            {
                success = true,
                data = new
                {
                    id = x.ID_,
                    question = x.QUESTION,
                    answer = x.ANSWER,
                    isActive = x.ISACTIVE ?? false,
                    userUpdate = x.USERUPDATE,
                    lastUpdate = x.LASTUPDATE,
                    nourut = x.NO_URUT
                }
            });
        }

        // POST: /api/FAQ/upsert
        // Body: { "id": null/number, "question": "...", "answer": "...", "isActive": true, "userUpdate": 3 }
        [HttpPost("upsert")]
        public async Task<IActionResult> Upsert([FromBody] FaqUpsertDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Data tidak valid.", errors = ModelState });

            var now = DateTime.UtcNow;

            if (dto.Id.HasValue && dto.Id.Value > 0)
            {
                // update
                var row = await _db.M_SOB_FAQ.FirstOrDefaultAsync(x => x.ID_ == dto.Id.Value);
                if (row == null)
                    return NotFound(new { success = false, message = "FAQ tidak ditemukan." });

                row.QUESTION = dto.Question.Trim();
                row.ANSWER = dto.Answer ?? "";
                row.ISACTIVE = dto.IsActive;
                row.USERUPDATE = dto.UserUpdate;
                row.LASTUPDATE = now;
                row.NO_URUT = dto.nourut;

                await _db.SaveChangesAsync();
                return Ok(new { success = true, message = "FAQ diperbarui.", id = row.ID_ });
            }
            else
            {
                // insert
                var row = new M_SOB_FAQ
                {
                    QUESTION = dto.Question.Trim(),
                    ANSWER = dto.Answer ?? "",
                    ISACTIVE = dto.IsActive,
                    USERUPDATE = dto.UserUpdate,
                    LASTUPDATE = now,
                    NO_URUT = dto.nourut
                };
                _db.M_SOB_FAQ.Add(row);
                await _db.SaveChangesAsync();
                return Ok(new { success = true, message = "FAQ ditambahkan.", id = row.ID_ });
            }
        }

        // DELETE: /api/FAQ/{id}?soft=true
        // soft=true → hanya set ISACTIVE=false, soft=false → hard delete
        //[HttpDelete("{id:int}")]
        //public async Task<IActionResult> Delete(int id, [FromQuery] bool soft = true, [FromQuery] int? userUpdate = null)
        //{
        //    var row = await _db.M_SOB_FAQ.FirstOrDefaultAsync(x => x.ID_ == id);
        //    if (row == null)
        //        return NotFound(new { success = false, message = "FAQ tidak ditemukan." });

        //    if (soft)
        //    {
        //        row.ISACTIVE = false;
        //        row.USERUPDATE = userUpdate;
        //        row.LASTUPDATE = DateTime.UtcNow;
        //        await _db.SaveChangesAsync();
        //        return Ok(new { success = true, message = "FAQ dinonaktifkan (soft delete)." });
        //    }
        //    else
        //    {
        //        _db.M_SOB_FAQ.Remove(row);
        //        await _db.SaveChangesAsync();
        //        return Ok(new { success = true, message = "FAQ dihapus." });
        //    }
        //}
    }
}

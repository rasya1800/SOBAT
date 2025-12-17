using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Models;

namespace sobat_backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    //[Authorize] // wajib Bearer token
    public class TermAndConditionController : ControllerBase
    {
        private readonly AppDbContext _db;
        public TermAndConditionController(AppDbContext db) => _db = db;

        // ✅ GET list ordered by NO_URUT ASC
        [HttpGet("list")]
        public async Task<IActionResult> List()
        {
            var items = await _db.M_SOB_TERM_AND_CONDITIONS
                .AsNoTracking()
                .Where(x => x.STATUS == true)
                .OrderBy(x => x.NO_URUT)
                .Select(x => new
                {
                    id = x.ID_,
                    noUrut = x.NO_URUT,
                    title = x.TITLE_TNC,
                    description = x.DESC_TNC,
                    status = x.STATUS,
                    userUpdate = x.USERUPDATE,
                    lastUpdate = x.LASTUPDATE
                })
                .ToListAsync();

            return Ok(new { success = true, data = items });
        }

        // ✅ ADD new Term & Condition
        [HttpPost("add")]
        public async Task<IActionResult> Add([FromBody] M_SOB_TERM_AND_CONDITIONS model)
        {
            if (string.IsNullOrWhiteSpace(model.TITLE_TNC) || string.IsNullOrWhiteSpace(model.DESC_TNC))
                return BadRequest(new { success = false, message = "Title dan Deskripsi wajib diisi." });

            model.LASTUPDATE = DateTime.UtcNow;

            _db.M_SOB_TERM_AND_CONDITIONS.Add(model);
            await _db.SaveChangesAsync();

            return Ok(new { success = true, message = "TNC berhasil ditambahkan.", data = model });
        }

        [HttpGet("listtncpp")]
        public async Task<IActionResult> GetAll()
        {
            var data = await _db.VW_M_SOB_TNC_AND_PRIVACY
                .OrderBy(x => x.SOURCE_TYPE)
                .ToListAsync();

            return Ok(data);
        }

    }
}

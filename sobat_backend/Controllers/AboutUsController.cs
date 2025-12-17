// Controllers/AboutUsController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Dtos;
using sobat_backend.Models;

namespace sobat_backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // wajib Bearer token
    public class AboutUsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public AboutUsController(AppDbContext db) => _db = db;

        /// GET /api/AboutUs/list?latest=true
        /// - latest=true → hanya ambil 1 paling baru
        /// - default → semua (maks 1000)
        [HttpGet("list")]
        public async Task<IActionResult> List()
        {
            var q = _db.M_SOB_ABOUT_US.AsNoTracking();
                var item = await q
                    .OrderBy(x => x.LASTUPDATE ?? DateTime.MinValue)
                    .ThenBy(x => x.ID_)
                    .Select(x => new AboutUsListItemDto
                    {
                        id = x.ID_,
                        aboutDesc = x.ABOUT_DESC,
                        userUpdate = x.USERUPDATE,
                        lastUpdate = x.LASTUPDATE
                    })
                    .FirstOrDefaultAsync();

                return Ok(new ApiResponse
                {
                    Success = true,
                    Data = item
                });
        }

        /// GET /api/AboutUs/{id}
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var x = await _db.M_SOB_ABOUT_US.AsNoTracking()
                .FirstOrDefaultAsync(e => e.ID_ == id);

            if (x == null)
                return NotFound(new ApiResponse { Success = false, Message = "Not found" });

            return Ok(new ApiResponse
            {
                Success = true,
                Data = new AboutUsListItemDto
                {
                    id = x.ID_,
                    aboutDesc = x.ABOUT_DESC,
                    userUpdate = x.USERUPDATE,
                    lastUpdate = x.LASTUPDATE
                }
            });
        }

        /// POST /api/AboutUs/add
        [HttpPost("add")]
        public async Task<IActionResult> Add([FromBody] AboutUsCreateDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.aboutDesc))
                return BadRequest(new ApiResponse { Success = false, Message = "aboutDesc wajib diisi." });

            var row = new M_SOB_ABOUT_US
            {
                ABOUT_DESC = dto.aboutDesc?.Trim(),
                USERUPDATE = dto.userUpdate,
                LASTUPDATE = DateTime.UtcNow
            };

            _db.M_SOB_ABOUT_US.Add(row);
            await _db.SaveChangesAsync();

            return Ok(new ApiResponse
            {
                Success = true,
                Message = "Created",
                Data = new { id = row.ID_ }
            });
        }

        /// PUT /api/AboutUs/update/{id}
        [HttpPut("update/{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] AboutUsUpdateDto dto)
        {
            var row = await _db.M_SOB_ABOUT_US.FirstOrDefaultAsync(e => e.ID_ == id);
            if (row == null)
                return NotFound(new ApiResponse { Success = false, Message = "Not found" });

            if (dto.aboutDesc != null)
                row.ABOUT_DESC = dto.aboutDesc.Trim();

            if (dto.userUpdate != null)
                row.USERUPDATE = dto.userUpdate;

            row.LASTUPDATE = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return Ok(new ApiResponse { Success = true, Message = "Updated" });
        }

        /// DELETE /api/AboutUs/delete/{id}
        //[HttpDelete("delete/{id:int}")]
        //public async Task<IActionResult> Delete(int id)
        //{
        //    var row = await _db.M_SOB_ABOUT_US.FirstOrDefaultAsync(e => e.ID_ == id);
        //    if (row == null)
        //        return NotFound(new ApiResponse { Success = false, Message = "Not found" });

        //    _db.M_SOB_ABOUT_US.Remove(row);
        //    await _db.SaveChangesAsync();

        //    return Ok(new ApiResponse { Success = true, Message = "Deleted" });
        //}
    }
}

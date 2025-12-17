using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sobat_backend.Data;
using sobat_backend.Dtos;
using sobat_backend.Models;

namespace sobat_backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AppConfigController : ControllerBase
    {
        private readonly AppDbContext _db;
        public AppConfigController(AppDbContext db) => _db = db;

        // GET api/appconfig/{id}
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var x = await _db.M_SOB_APPCONFIG.AsNoTracking()
                         .FirstOrDefaultAsync(z => z.ID == id);
            if (x is null) return NotFound(new { error = "Not found" });
            return Ok(x);
        }

        // GET api/appconfig/check?platform=ANDROID&package=com.company.app&current=1.3.0
        [HttpGet("check")]
        public async Task<IActionResult> Check(
            [FromQuery] string platform,
            [FromQuery] string package,
            [FromQuery] string? current // optional
        )
        {
            if (string.IsNullOrWhiteSpace(platform) || string.IsNullOrWhiteSpace(package))
                return BadRequest(new { error = "platform & package are required" });

            var cfg = await _db.M_SOB_APPCONFIG.AsNoTracking()
                .Where(x => x.ISACTIVE && x.PLATFORM == platform || x.PACKAGENAME == package)
                //.OrderByDescending(x => x.UPDATEDAT).ThenByDescending(x => x.ID)
                .Select(x => new
                {
                    x.PLATFORM,
                    x.PACKAGENAME,
                    x.LATESTVERSION,
                    x.VERSIONCODE,
                    x.UPDATETYPE,
                    x.UPDATEURL,
                    x.MESSAGE,
                    x.HASHCHECKSUM
                })
                .FirstOrDefaultAsync();

            if (cfg is null) return NotFound(new { error = "Config not found" });

            var decision = "none";
            if (!string.IsNullOrWhiteSpace(current))
            {
                var cmp = CompareVersions(current, cfg.LATESTVERSION);
                if (cmp < 0)
                {
                    var ut = (cfg.UPDATETYPE ?? "").ToUpperInvariant();
                    if (ut == "FORCE") decision = "force";
                    else if (ut == "OPTIONAL") decision = "optional";
                }
            }

            var dto = new AppConfigDto(
                cfg.PLATFORM,
                cfg.PACKAGENAME,
                cfg.LATESTVERSION,
                cfg.VERSIONCODE,
                cfg.UPDATETYPE,
                cfg.UPDATEURL,
                cfg.MESSAGE,
                cfg.HASHCHECKSUM,
                decision
            );

            return Ok(dto);
        }

        // util: bandingkan "1.2.3"
        private static int CompareVersions(string a, string b)
        {
            static List<int> Parse(string v) =>
                v.Split('.', StringSplitOptions.RemoveEmptyEntries)
                 .Select(s => int.TryParse(s.Trim(), out var n) ? n : 0)
                 .ToList();

            var av = Parse(a);
            var bv = Parse(b);
            var len = Math.Max(av.Count, bv.Count);
            for (int i = 0; i < len; i++)
            {
                var ai = i < av.Count ? av[i] : 0;
                var bi = i < bv.Count ? bv[i] : 0;
                if (ai < bi) return -1;
                if (ai > bi) return 1;
            }
            return 0;
        }
    }
}

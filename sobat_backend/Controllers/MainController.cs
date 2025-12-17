using Microsoft.AspNetCore.Mvc;
using sobat_backend.Services;

namespace sobat_backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MailController : ControllerBase
    {
        private readonly MailService _mail;

        public MailController(MailService mail)
        {
            _mail = mail;
        }

        [HttpPost("send")]
        public async Task<IActionResult> SendTestEmail([FromQuery] string to)
        {
            var subject = "Test Email dari SOBAT Backend";
            var body = "<h3>Hello!</h3><p>Email ini dikirim dari API .NET Core via Office365 SMTP.</p>";

            var sent = await _mail.SendEmailAsync(to, subject, body);
            return Ok(new { success = sent, message = sent ? "Email terkirim ✅" : "Gagal kirim email ❌" });
        }
    }
}

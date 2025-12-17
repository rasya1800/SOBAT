using Microsoft.Extensions.Options;
using sobat_backend.Config;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace sobat_backend.Services
{
    public class MailService
    {
        private readonly MailSettings _settings;

        public MailService(IOptions<MailSettings> settings)
        {
            _settings = settings.Value;
        }

        public async Task<bool> SendEmailAsync(object to, string subject, string bodyHtml, string? cc = null)
        {
            try
            {
                using var client = new SmtpClient(_settings.Host, _settings.Port)
                {
                    Credentials = new NetworkCredential(_settings.UserName, _settings.Password),
                    EnableSsl = _settings.EnableSsl
                };

                var mail = new MailMessage
                {
                    From = new MailAddress(_settings.From, _settings.DisplayName),
                    Subject = subject,
                    Body = bodyHtml,
                    IsBodyHtml = true
                };

                // 🔹 Support array OR string (separated by ';' / ',')
                IEnumerable<string> recipients;

                if (to is string toStr)
                {
                    recipients = toStr.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
                                      .Select(x => x.Trim());
                }
                else if (to is IEnumerable<string> list)
                {
                    recipients = list;
                }
                else
                {
                    throw new ArgumentException("Invalid recipient format", nameof(to));
                }

                foreach (var addr in recipients)
                    mail.To.Add(addr);

                if (!string.IsNullOrEmpty(cc))
                {
                    foreach (var addr in cc.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
                                           .Select(x => x.Trim()))
                        mail.CC.Add(addr);
                }

                await client.SendMailAsync(mail);
                Console.WriteLine($"✅ Email terkirim ke: {string.Join(", ", recipients)}");
                return true;
            }
            catch (SmtpException ex)
            {
                Console.WriteLine($"SMTP Error: {ex.Message}");
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Email Error: {ex.Message}");
                return false;
            }
        }

    }
}

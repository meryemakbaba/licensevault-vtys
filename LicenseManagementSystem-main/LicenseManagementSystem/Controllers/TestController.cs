using LicenseManagementSystem.Data.Repositories;
using LicenseManagementSystem.Services;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManagementSystem.Controllers
{
    /// <summary>
    /// Sadece Development ortamında aktif olan test controller'ı.
    /// Production'da bu route'lara erişim engellenmiştir.
    /// </summary>
    [Route("test")]
    public class TestController : Controller
    {
        private readonly IEmailService _email;
        private readonly ILicenseRepository _licenseRepo;
        private readonly IWebHostEnvironment _env;

        public TestController(IEmailService email, ILicenseRepository licenseRepo, IWebHostEnvironment env)
        {
            _email       = email;
            _licenseRepo = licenseRepo;
            _env         = env;
        }

        [HttpGet("send-email")]
        public async Task<IActionResult> SendEmail()
        {
            if (!_env.IsDevelopment())
                return NotFound();

            var to      = "mrymakbaba@gmail.com";
            var subject = "[LicenseVault TEST] SMTP Bağlantısı Başarılı";
            var body    = $"""
                <div style="font-family:Arial,sans-serif;max-width:520px;margin:40px auto;border:1px solid #e0e0e0;border-radius:8px;overflow:hidden;">
                  <div style="background:#1e3a5f;padding:24px 32px;">
                    <h2 style="color:#D8B676;margin:0;">&#x2705; LicenseVault &mdash; Test Maili</h2>
                  </div>
                  <div style="padding:28px 32px;">
                    <p style="font-size:15px;color:#212121;">SMTP yapılandırması başarıyla doğrulandı.</p>
                    <p style="font-size:13px;color:#616161;">Bu mail <b>TestController</b> üzerinden manuel olarak tetiklenmiştir.<br>
                    Gerçek bildirimler gece yarısı otomatik gönderilecektir.</p>
                    <hr style="border:none;border-top:1px solid #eee;margin:20px 0;">
                    <p style="font-size:11px;color:#9e9e9e;">Gönderim zamanı: {DateTime.Now:dd.MM.yyyy HH:mm:ss}</p>
                  </div>
                </div>
                """;

            try
            {
                await _email.SendAsync(to, subject, body, "SMTP Test");
                return Ok($"✅ Mail başarıyla gönderildi → {to}");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"❌ Mail gönderilemedi: {ex.Message}");
            }
        }

        [HttpGet("trigger-check")]
        public async Task<IActionResult> TriggerCheck()
        {
            if (!_env.IsDevelopment())
                return NotFound();

            var today   = DateTime.Today;
            var results = new List<string>();
            var licenses = await _licenseRepo.GetActiveWithDetailsAsync();

            foreach (var lic in licenses)
            {
                var daysLeft = (lic.EndDate.Date - today).Days;
                var to       = lic.Customer!.ContactEmail;
                if (string.IsNullOrWhiteSpace(to)) continue;
                var provider = lic.Provider!.ProviderName;
                var customer = lic.Customer.CustomerName;

                string? subject = null;
                string? body    = null;

                if (daysLeft < 0 && !lic.IsExpiredNotificationSent)
                {
                    subject = $"[TEST] Lisansınızın Süresi Doldu — {provider}";
                    body    = BuildSimpleBody("⛔ Süresi Doldu", $"{customer} — {provider} lisansı {lic.EndDate:dd.MM.yyyy} tarihinde sona erdi.");
                }
                else if (daysLeft == 30 || daysLeft == 10 || daysLeft == 1)
                {
                    subject = $"[TEST] {daysLeft} Gün Kaldı — {provider}";
                    body    = BuildSimpleBody($"⚠️ {daysLeft} Gün Kaldı", $"{customer} — {provider} lisansı {lic.EndDate:dd.MM.yyyy} tarihinde sona erecek.");
                }

                if (subject != null && body != null)
                {
                    try
                    {
                        await _email.SendAsync(to!, subject, body, "Trigger Test", licenseId: lic.LicenseId);
                        results.Add($"✅ {to} → {subject}");
                    }
                    catch (Exception ex)
                    {
                        results.Add($"❌ {to} → {ex.Message}");
                    }
                }
            }

            if (!results.Any())
                return Ok("ℹ️ Bugün için gönderilecek bildirim bulunamadı (30/10/1 gün veya süresi dolmuş lisans yok).");

            return Ok(string.Join("\n", results));
        }

        private static string BuildSimpleBody(string title, string message) => $"""
            <div style="font-family:Arial,sans-serif;max-width:520px;margin:40px auto;padding:28px;border:1px solid #e0e0e0;border-radius:8px;">
              <h3 style="color:#1e3a5f;">{title}</h3>
              <p style="color:#424242;">{message}</p>
              <hr style="border:none;border-top:1px solid #eee;">
              <p style="font-size:11px;color:#9e9e9e;">Test gönderimi — {DateTime.Now:dd.MM.yyyy HH:mm:ss}</p>
            </div>
            """;
    }
}

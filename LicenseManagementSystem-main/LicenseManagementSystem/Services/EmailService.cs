using System.Net;
using System.Net.Mail;
using LicenseManagementSystem.Data.Repositories;
using LicenseManagementSystem.Models;

namespace LicenseManagementSystem.Services
{
    /// <summary>
    /// Gmail SMTP üzerinden mail gönderir ve her gönderimi saf SQL (IMailLogRepository) ile mail_logs tablosuna kaydeder.
    /// </summary>
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<EmailService> _logger;
        private readonly IMailLogRepository _mailLogRepo;

        public EmailService(IConfiguration config, ILogger<EmailService> logger, IMailLogRepository mailLogRepo)
        {
            _config      = config;
            _logger      = logger;
            _mailLogRepo = mailLogRepo;
        }

        public async Task SendAsync(string to, string subject, string htmlBody, string reason = "",
                                    int? licenseId = null, int? customerId = null)
        {
            var smtp   = _config["Email:Smtp"]!;
            var port   = int.Parse(_config["Email:Port"]!);
            var sender = _config["Email:SenderAddress"]!;
            var pass   = _config["Email:Password"]!;
            var name   = _config["Email:SenderName"] ?? "LicenseVault";

            var log = new MailLog
            {
                To        = to,
                Subject   = subject,
                HtmlBody  = htmlBody,
                Reason    = reason,
                LicenseId = licenseId,
                // chk_mail_logs_single_owner: lisansa bağlı mailde müşteri ayrıca yazılmaz
                CustomerId = licenseId.HasValue ? null : customerId,
                SentAt    = DateTime.Now,
                IsSuccess = false
            };

            try
            {
                using var client = new SmtpClient(smtp, port)
                {
                    EnableSsl   = true,
                    Credentials = new NetworkCredential(sender, pass)
                };

                using var message = new MailMessage
                {
                    From       = new MailAddress(sender, name),
                    Subject    = subject,
                    Body       = htmlBody,
                    IsBodyHtml = true
                };
                message.To.Add(to);

                await client.SendMailAsync(message);

                log.IsSuccess = true;
                _logger.LogInformation("[EmailService] ✓ {To} → {Subject}", to, subject);
            }
            catch (Exception ex)
            {
                log.IsSuccess    = false;
                log.ErrorMessage = ex.Message;
                _logger.LogError(ex, "[EmailService] ✗ {To}", to);
                throw;
            }
            finally
            {
                await _mailLogRepo.InsertAsync(log);
            }
        }

        // ── Bildirim mail şablonları ────────────────────────────────────────

        public static string WelcomeBody(string customerName) =>
            EmailTemplates.Build(
                trTitle:    "Hoş Geldiniz!",
                trGreeting: $"Sayın <b>{customerName}</b>,",
                trMessage:  "LicenseVault sistemine kaydınız başarıyla oluşturuldu. Artık lisanslarınızı takip edebilir, süresi yaklaşan lisanslar için otomatik bildirimler alabilirsiniz.",
                trDetail:   "Sisteme giriş yaparak aktif lisanslarınızı görüntüleyebilirsiniz.",
                trAction:   "Herhangi bir sorunuz için sistem yöneticinizle iletişime geçebilirsiniz.",
                enTitle:    "Welcome!",
                enGreeting: $"Dear <b>{customerName}</b>,",
                enMessage:  "Your account has been successfully created in LicenseVault. You can now track your licenses and receive automatic notifications for expiring ones.",
                enDetail:   "Log in to the system to view your active licenses.",
                enAction:   "Please contact your system administrator if you have any questions.",
                color: "#2e7d32", icon: "✅");

        public static string LicenseAssignedBody(string customerName, string providerName,
                                                  string licenseKey, string startDate, string endDate) =>
            EmailTemplates.Build(
                trTitle:    "Yeni Lisans Tanımlandı",
                trGreeting: $"Sayın <b>{customerName}</b>,",
                trMessage:  $"<b>{providerName}</b> tarafından sağlanan yeni bir lisans hesabınıza tanımlandı.",
                trDetail:   $"Lisans Anahtarı: <code>{licenseKey}</code><br>Başlangıç: <b>{startDate}</b> &nbsp;|&nbsp; Bitiş: <b>{endDate}</b>",
                trAction:   "Süresi dolmadan önce yenileme işlemini gerçekleştirmenizi hatırlatırız.",
                enTitle:    "New License Assigned",
                enGreeting: $"Dear <b>{customerName}</b>,",
                enMessage:  $"A new license provided by <b>{providerName}</b> has been assigned to your account.",
                enDetail:   $"License Key: <code>{licenseKey}</code><br>Start: <b>{startDate}</b> &nbsp;|&nbsp; End: <b>{endDate}</b>",
                enAction:   "Please remember to renew your license before it expires.",
                color: "#1565c0", icon: "🔑");

        public static string ExpiryWarningBody(string customerName, string providerName,
                                                string licenseKey, string endDate, int daysLeft)
        {
            var color = daysLeft == 1 ? "#c62828" : daysLeft == 10 ? "#e65100" : "#1565c0";
            var icon  = daysLeft == 1 ? "🔴" : daysLeft == 10 ? "🟠" : "🔵";
            return EmailTemplates.Build(
                trTitle:    $"Lisans Bitişine {daysLeft} Gün Kaldı",
                trGreeting: $"Sayın <b>{customerName}</b>,",
                trMessage:  $"<b>{providerName}</b> lisansınız <b>{endDate}</b> tarihinde sona erecektir.",
                trDetail:   $"Lisans Anahtarı: <code>{licenseKey}</code><br>Kalan Süre: <b>{daysLeft} gün</b>",
                trAction:   "Hizmet kesintisi yaşamamak için lisansınızı zamanında yenilemenizi öneririz.",
                enTitle:    $"{daysLeft} Day{(daysLeft == 1 ? "" : "s")} Left Until License Expiry",
                enGreeting: $"Dear <b>{customerName}</b>,",
                enMessage:  $"Your <b>{providerName}</b> license will expire on <b>{endDate}</b>.",
                enDetail:   $"License Key: <code>{licenseKey}</code><br>Remaining: <b>{daysLeft} day{(daysLeft == 1 ? "" : "s")}</b>",
                enAction:   "We recommend renewing your license in time to avoid any service interruption.",
                color: color, icon: icon);
        }

        public static string ExpiredBody(string customerName, string providerName,
                                          string licenseKey, string endDate) =>
            EmailTemplates.Build(
                trTitle:    "Lisans Süresi Doldu",
                trGreeting: $"Sayın <b>{customerName}</b>,",
                trMessage:  $"<b>{providerName}</b> lisansınızın süresi <b>{endDate}</b> tarihinde dolmuştur.",
                trDetail:   $"Lisans Anahtarı: <code>{licenseKey}</code>",
                trAction:   "Lütfen lisansınızı en kısa sürede yenileyin.",
                enTitle:    "License Expired",
                enGreeting: $"Dear <b>{customerName}</b>,",
                enMessage:  $"Your <b>{providerName}</b> license expired on <b>{endDate}</b>.",
                enDetail:   $"License Key: <code>{licenseKey}</code>",
                enAction:   "Please renew your license as soon as possible.",
                color: "#b71c1c", icon: "⛔");
    }
}

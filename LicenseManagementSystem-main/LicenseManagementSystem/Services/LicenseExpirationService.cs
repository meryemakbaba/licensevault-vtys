using LicenseManagementSystem.Data.Repositories;

namespace LicenseManagementSystem.Services
{
    public class LicenseExpirationService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<LicenseExpirationService> _logger;

        private static TimeSpan TimeUntilMidnight()
        {
            var now = DateTime.Now;
            return now.Date.AddDays(1) - now;
        }

        public LicenseExpirationService(IServiceScopeFactory scopeFactory,
                                        ILogger<LicenseExpirationService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger       = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("[LicenseExpirationService] Başlatıldı.");

            var delay = TimeUntilMidnight();
            _logger.LogInformation("[LicenseExpirationService] İlk kontrol {Delay:hh\\:mm\\:ss} sonra yapılacak.", delay);
            await Task.Delay(delay, stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try   { await CheckAndNotifyAsync(stoppingToken); }
                catch (Exception ex)
                { _logger.LogError(ex, "[LicenseExpirationService] Kontrol sırasında hata."); }

                await Task.Delay(TimeUntilMidnight(), stoppingToken);
            }

            _logger.LogInformation("[LicenseExpirationService] Durduruldu.");
        }

        protected internal virtual async Task CheckAndNotifyAsync(CancellationToken ct)
        {
            using var scope      = _scopeFactory.CreateScope();
            var licenseRepo      = scope.ServiceProvider.GetRequiredService<ILicenseRepository>();
            var emailService     = scope.ServiceProvider.GetRequiredService<IEmailService>();

            var today = DateTime.Today;
            _logger.LogInformation("[LicenseExpirationService] {Date} için kontrol başlıyor...", today.ToString("dd.MM.yyyy"));

            var licenses = await licenseRepo.GetActiveWithDetailsAsync(ct);

            int sent = 0;

            foreach (var license in licenses)
            {
                var daysLeft     = (license.EndDate.Date - today).Days;
                var to           = license.Customer!.ContactEmail;
                if (string.IsNullOrWhiteSpace(to)) continue;   // customer_notification_emails'te adres yok
                var customerName = license.Customer.CustomerName;
                var providerName = license.Provider!.ProviderName;
                var key          = string.IsNullOrEmpty(license.LicenseKey) ? "—" : license.LicenseKey;
                var endDate      = license.EndDate.ToString("dd MMMM yyyy");

                if (daysLeft < 0 && !license.IsExpiredNotificationSent)
                {
                    var subject = $"[LicenseVault] Lisans Süresi Doldu / License Expired — {providerName}";
                    var body    = EmailService.ExpiredBody(customerName, providerName, key, endDate);
                    // "Süre doldu maili gönderildi" bilgisi bu EXPIRED mail_logs kaydından türetilir.
                    await TrySendAsync(emailService, to, subject, body,
                        $"Lisans Süresi Doldu / License Expired — {providerName}", license.LicenseId);
                    license.IsExpiredNotificationSent = true;
                    sent++;
                    continue;
                }

                if (daysLeft == 30 || daysLeft == 10 || daysLeft == 1)
                {
                    var subject = $"[LicenseVault] {daysLeft} Gün / Days — {providerName}";
                    var body    = EmailService.ExpiryWarningBody(customerName, providerName, key, endDate, daysLeft);
                    await TrySendAsync(emailService, to, subject, body,
                        $"Uyarı {daysLeft} Gün / Warning {daysLeft} Days — {providerName}", license.LicenseId);
                    sent++;
                }
            }

            _logger.LogInformation("[LicenseExpirationService] Tamamlandı. Gönderilen: {Count}", sent);
        }

        private async Task TrySendAsync(IEmailService emailService, string to,
                                         string subject, string body, string reason, int licenseId)
        {
            try   { await emailService.SendAsync(to, subject, body, reason, licenseId: licenseId); }
            catch (Exception ex)
            { _logger.LogError(ex, "[LicenseExpirationService] Mail gönderilemedi → {To}", to); }
        }
    }
}

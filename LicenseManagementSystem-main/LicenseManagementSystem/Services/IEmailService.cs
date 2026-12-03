namespace LicenseManagementSystem.Services
{
    public interface IEmailService
    {
        /// <summary>
        /// Mail gönderir ve sonucu MailLog tablosuna kaydeder.
        /// </summary>
        /// <param name="to">Alıcı e-posta</param>
        /// <param name="subject">Konu</param>
        /// <param name="htmlBody">HTML içerik</param>
        /// <param name="reason">Gönderim sebebi (ör. "Hoş Geldiniz / Welcome")</param>
        /// <param name="licenseId">Mail bir lisansla ilgiliyse lisans ID (mail_logs.license_id)</param>
        /// <param name="customerId">Lisanssız müşteri maili ise müşteri ID; licenseId verilmişse yok sayılır
        /// (chk_mail_logs_single_owner: müşteri lisanstan türetilir)</param>
        Task SendAsync(string to, string subject, string htmlBody, string reason = "",
                       int? licenseId = null, int? customerId = null);

        /// <summary>
        /// İki dilli bildirim e-postası için HTML şablonu oluşturur.
        /// Üstte Türkçe, altta İngilizce bölüm yer alır.
        /// </summary>
        static string BuildBilingualBody(
            string trTitle, string trGreeting, string trMessage, string trDetail, string trAction,
            string enTitle, string enGreeting, string enMessage, string enDetail, string enAction,
            string color, string icon) => EmailTemplates.Build(
                trTitle, trGreeting, trMessage, trDetail, trAction,
                enTitle, enGreeting, enMessage, enDetail, enAction,
                color, icon);
    }
}

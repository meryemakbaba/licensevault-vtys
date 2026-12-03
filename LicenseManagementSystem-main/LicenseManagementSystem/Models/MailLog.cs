namespace LicenseManagementSystem.Models
{
    public class MailLog
    {
        public int Id { get; set; }

        public int? CustomerId { get; set; }
        public int? LicenseId { get; set; }
        public int? NotificationTypeId { get; set; }

        /// <summary>Alıcı e-posta adresi</summary>
        public string To { get; set; } = "";

        /// <summary>Mail konusu</summary>
        public string Subject { get; set; } = "";

        /// <summary>Gönderim sebebi (TR / EN)</summary>
        public string Reason { get; set; } = "";

        /// <summary>Tam HTML içerik</summary>
        public string HtmlBody { get; set; } = "";

        /// <summary>Gönderim zamanı</summary>
        public DateTime SentAt { get; set; } = DateTime.Now;

        /// <summary>Başarılı mı?</summary>
        public bool IsSuccess { get; set; }

        /// <summary>Hata mesajı (başarısız ise)</summary>
        public string? ErrorMessage { get; set; }
    }
}

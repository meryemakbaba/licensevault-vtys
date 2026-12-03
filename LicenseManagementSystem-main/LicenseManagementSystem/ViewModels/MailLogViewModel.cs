using LicenseManagementSystem.Models;

namespace LicenseManagementSystem.ViewModels
{
    public class MailLogViewModel
    {
        public MailLog Log { get; set; } = null!;

        /// <summary>
        /// Customers tablosundan MailLog.To e-postasıyla eşleşen müşteri adı.
        /// Eşleşme bulunamazsa null.
        /// </summary>
        public string? CustomerName { get; set; }
    }
}

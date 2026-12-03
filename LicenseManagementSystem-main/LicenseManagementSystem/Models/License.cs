using System.ComponentModel.DataAnnotations;
using LicenseManagementSystem.Services;

namespace LicenseManagementSystem.Models
{
    public class License
    {
        public int LicenseId { get; set; }

        [Required(ErrorMessageResourceType = typeof(ValidationMessages),
                  ErrorMessageResourceName = nameof(ValidationMessages.Required))]
        public int CustomerId { get; set; }
        public Customer? Customer { get; set; }

        /// <summary>
        /// UI formundaki tedarikçi -> ürün kademeli seçimi için yardımcı alan.
        /// Veritabanı (licenses tablosu) 3NF gereği provider_id sütununu tutmaz;
        /// tedarikçi bilgisi product_id -> products.provider_id üzerinden JOIN ile gelir.
        /// </summary>
        public int ProviderId { get; set; }
        public Provider? Provider { get; set; }

        public int? ProductId { get; set; }
        public Product? Product { get; set; }

        public int? CreatedByUserId { get; set; }

        [StringLength(100,
            ErrorMessageResourceType = typeof(ValidationMessages),
            ErrorMessageResourceName = nameof(ValidationMessages.StringLengthMax))]
        public string? LicenseKey { get; set; }

        [Range(1, 100000)]
        public int SeatCount { get; set; } = 1;

        [Required(ErrorMessageResourceType = typeof(ValidationMessages),
                  ErrorMessageResourceName = nameof(ValidationMessages.Required))]
        public DateTime StartDate { get; set; }

        [Required(ErrorMessageResourceType = typeof(ValidationMessages),
                  ErrorMessageResourceName = nameof(ValidationMessages.Required))]
        public DateTime EndDate { get; set; }

        public bool IsActive { get; set; } = true;

        public bool IsExpiredNotificationSent { get; set; } = false;
    }
}

using System.ComponentModel.DataAnnotations;
using LicenseManagementSystem.Services;

namespace LicenseManagementSystem.Models
{
    public class Product
    {
        public int ProductId { get; set; }

        [Required(ErrorMessageResourceType = typeof(ValidationMessages),
                  ErrorMessageResourceName = nameof(ValidationMessages.Required))]
        [StringLength(150, MinimumLength = 2,
            ErrorMessageResourceType = typeof(ValidationMessages),
            ErrorMessageResourceName = nameof(ValidationMessages.StringLengthRange))]
        public string Name { get; set; } = "";

        [StringLength(80,
            ErrorMessageResourceType = typeof(ValidationMessages),
            ErrorMessageResourceName = nameof(ValidationMessages.StringLengthMax))]
        public string Category { get; set; } = "Software";

        [Range(0, 10000000)]
        public decimal AnnualListPrice { get; set; }

        [StringLength(250,
            ErrorMessageResourceType = typeof(ValidationMessages),
            ErrorMessageResourceName = nameof(ValidationMessages.StringLengthMax))]
        public string? Description { get; set; }

        [Required(ErrorMessageResourceType = typeof(ValidationMessages),
                  ErrorMessageResourceName = nameof(ValidationMessages.Required))]
        public int ProviderId { get; set; }

        public Provider? Provider { get; set; }

        public ICollection<License>? Licenses { get; set; }
    }
}

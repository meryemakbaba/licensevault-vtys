using System.ComponentModel.DataAnnotations;
using LicenseManagementSystem.Services;

namespace LicenseManagementSystem.Models
{
    public class Provider
    {
        public int ProviderId { get; set; }

        [Required(ErrorMessageResourceType = typeof(ValidationMessages),
                  ErrorMessageResourceName = nameof(ValidationMessages.Required))]
        [StringLength(150, MinimumLength = 2,
            ErrorMessageResourceType = typeof(ValidationMessages),
            ErrorMessageResourceName = nameof(ValidationMessages.StringLengthRange))]
        public string ProviderName { get; set; } = "";

        [EmailAddress(ErrorMessageResourceType = typeof(ValidationMessages),
                      ErrorMessageResourceName = nameof(ValidationMessages.Email))]
        [StringLength(150,
            ErrorMessageResourceType = typeof(ValidationMessages),
            ErrorMessageResourceName = nameof(ValidationMessages.StringLengthMax))]
        public string? SupportEmail { get; set; }

        [StringLength(200,
            ErrorMessageResourceType = typeof(ValidationMessages),
            ErrorMessageResourceName = nameof(ValidationMessages.StringLengthMax))]
        public string? Website { get; set; }

        [StringLength(250,
            ErrorMessageResourceType = typeof(ValidationMessages),
            ErrorMessageResourceName = nameof(ValidationMessages.StringLengthMax))]
        public string? Description { get; set; }

        public ICollection<License>? Licenses { get; set; }
        public ICollection<Product>? Products { get; set; }
    }
}

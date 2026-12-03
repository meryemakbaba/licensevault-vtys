using System.ComponentModel.DataAnnotations;
using LicenseManagementSystem.Services;

namespace LicenseManagementSystem.Models
{
    public class Customer
    {
        public int CustomerId { get; set; }

        [Required(ErrorMessageResourceType = typeof(ValidationMessages),
                  ErrorMessageResourceName = nameof(ValidationMessages.Required))]
        [StringLength(150, MinimumLength = 2,
            ErrorMessageResourceType = typeof(ValidationMessages),
            ErrorMessageResourceName = nameof(ValidationMessages.StringLengthRange))]
        public string CustomerName { get; set; } = "";

        [StringLength(20,
            ErrorMessageResourceType = typeof(ValidationMessages),
            ErrorMessageResourceName = nameof(ValidationMessages.StringLengthMax))]
        public string? TaxNumber { get; set; }

        [Required(ErrorMessageResourceType = typeof(ValidationMessages),
                  ErrorMessageResourceName = nameof(ValidationMessages.Required))]
        [EmailAddress(ErrorMessageResourceType = typeof(ValidationMessages),
                      ErrorMessageResourceName = nameof(ValidationMessages.Email))]
        [StringLength(150,
            ErrorMessageResourceType = typeof(ValidationMessages),
            ErrorMessageResourceName = nameof(ValidationMessages.StringLengthMax))]
        public string ContactEmail { get; set; } = "";

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ICollection<License>? Licenses { get; set; }
    }
}

using System.Globalization;

namespace LicenseManagementSystem.Services
{
    /// <summary>
    /// Data annotation attribute'larında ErrorMessageResourceType olarak kullanılır.
    /// Her property, çağrıldığı anki Thread.CurrentUICulture'a göre doğru dili döner.
    /// </summary>
    public static class ValidationMessages
    {
        private static bool IsTr =>
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr";

        // [Required]
        public static string Required =>
            IsTr ? "Bu alan zorunludur." : "This field is required.";

        // [EmailAddress]
        public static string Email =>
            IsTr ? "Geçerli bir e-posta adresi giriniz." : "Please enter a valid email address.";

        // [StringLength] – {0} alan adı, {1} max, {2} min
        public static string StringLengthMax =>
            IsTr ? "Bu alan en fazla {1} karakter olabilir." : "The field may not exceed {1} characters.";

        public static string StringLengthRange =>
            IsTr ? "Bu alan {2} ile {1} karakter arasında olmalıdır." : "The field must be between {2} and {1} characters.";
    }
}

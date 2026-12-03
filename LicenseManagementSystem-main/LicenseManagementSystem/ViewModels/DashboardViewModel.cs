using LicenseManagementSystem.Models;

namespace LicenseManagementSystem.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalActiveCustomers { get; set; }
        public int TotalActiveProviders { get; set; }
        public int TotalActiveLicenses { get; set; }
        public int ExpiringLicensesCount { get; set; }
        public List<License> ExpiringLicenses { get; set; } = new();

        // Doughnut: Tedarikçi bazında aktif lisans dağılımı
        public List<string> ProviderChartLabels { get; set; } = new();
        public List<int>    ProviderChartData   { get; set; } = new();

        // Bar: Önümüzdeki 6 ayda biten lisans sayıları
        public List<string> ExpiryChartLabels { get; set; } = new();
        public List<int>    ExpiryChartData   { get; set; } = new();
    }
}

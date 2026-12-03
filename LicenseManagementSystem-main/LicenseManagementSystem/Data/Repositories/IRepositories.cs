using LicenseManagementSystem.Models;
using LicenseManagementSystem.ViewModels;

namespace LicenseManagementSystem.Data.Repositories
{
    public interface ICustomerRepository
    {
        Task<List<Customer>> GetAllAsync();
        Task<List<Customer>> GetActiveForDropdownAsync();
        Task<Customer?> GetByIdAsync(int id);
        Task<Customer?> GetByIdWithLicensesAsync(int id);
        Task<int> CreateAsync(Customer customer);
        Task<bool> UpdateAsync(Customer customer);
        Task<bool> HasActiveLicensesAsync(int customerId);
        Task<bool> HasAnyLicensesAsync(int customerId);
        Task<bool> DeleteAsync(int id);
        Task<Dictionary<string, string>> GetEmailToNameMapAsync();
        Task<string?> FindNameByEmailAsync(string email);
    }

    public interface IProviderRepository
    {
        Task<List<Provider>> GetAllAsync();
        Task<Provider?> GetByIdAsync(int id);
        Task<Provider?> GetByIdWithLicensesAsync(int id);
        Task<int> CreateAsync(Provider provider);
        Task<bool> UpdateAsync(Provider provider);
        Task<bool> HasActiveLicensesAsync(int providerId);
        Task<bool> HasProductsAsync(int providerId);
        Task<bool> DeleteAsync(int id);
    }

    public interface IProductRepository
    {
        Task<List<Product>> GetAllWithProviderAsync();
        Task<Product?> GetByIdAsync(int id);
        Task<List<Product>> GetByProviderAsync(int providerId);
        Task<int> CreateAsync(Product product);
        Task<bool> UpdateAsync(Product product);
    }

    public interface ILicenseRepository
    {
        Task<List<License>> GetAllWithDetailsAsync();
        Task<License?> GetByIdAsync(int id);
        Task<License?> GetByIdWithDetailsAsync(int id);
        Task<List<License>> GetActiveWithDetailsAsync(CancellationToken ct = default);
        Task<int> CreateAsync(License license);
        Task<bool> UpdateAsync(License license);
        Task<bool> DeleteAsync(int id);
    }

    public interface IUserRepository
    {
        Task<User?> GetActiveByUsernameAsync(string username);
        Task EnsureDefaultUserAsync(string username, string passwordHash);
    }

    public interface IMailLogRepository
    {
        Task<List<MailLogViewModel>> GetAllWithCustomerAsync();
        Task<MailLogViewModel?> GetByIdWithCustomerAsync(int id);
        Task InsertAsync(MailLog log);
    }

    public interface IDashboardRepository
    {
        Task<DashboardViewModel> GetDashboardAsync();
    }

    public interface IVtysReportsRepository
    {
        Task<List<VtysSqlReportItem>> GetAllReportsAsync();
    }
}

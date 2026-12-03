using LicenseManagementSystem.Data.Repositories;
using LicenseManagementSystem.Models;
using LicenseManagementSystem.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace LicenseManagementSystem.Tests.Services;

public class TestableLicenseExpirationService : LicenseExpirationService
{
    public TestableLicenseExpirationService(IServiceScopeFactory scopeFactory)
        : base(scopeFactory, NullLogger<LicenseExpirationService>.Instance) { }

    public Task RunCheckAsync(CancellationToken ct = default)
        => CheckAndNotifyAsync(ct);
}

public class LicenseExpirationServiceTests
{
    private readonly Mock<ILicenseRepository>         _licenseRepoMock;
    private readonly Mock<IEmailService>              _emailMock;
    private readonly TestableLicenseExpirationService _sut;

    public LicenseExpirationServiceTests()
    {
        _licenseRepoMock = new Mock<ILicenseRepository>();
        _emailMock       = new Mock<IEmailService>();

        var services = new ServiceCollection();
        services.AddSingleton(_licenseRepoMock.Object);
        services.AddSingleton(_emailMock.Object);
        var provider = services.BuildServiceProvider();

        var scopeFactoryMock = new Mock<IServiceScopeFactory>();
        var scopeMock        = new Mock<IServiceScope>();
        scopeMock.Setup(s => s.ServiceProvider).Returns(provider);
        scopeFactoryMock.Setup(f => f.CreateScope()).Returns(scopeMock.Object);

        _sut = new TestableLicenseExpirationService(scopeFactoryMock.Object);
    }

    private static License MakeLicense(int id, int daysFromToday, bool isActive = true, bool expiredNotificationSent = false) => new()
    {
        LicenseId                 = id,
        CustomerId                = 1,
        ProductId                 = 1,
        ProviderId                = 1,
        LicenseKey                = $"TEST-KEY-{id:000}",
        StartDate                 = DateTime.Today.AddDays(-30),
        EndDate                   = DateTime.Today.AddDays(daysFromToday),
        IsActive                  = isActive,
        IsExpiredNotificationSent = expiredNotificationSent,
        Customer                  = new Customer { CustomerId = 1, CustomerName = "Test Müşteri", ContactEmail = "test@example.com", IsActive = true },
        Provider                  = new Provider { ProviderId = 1, ProviderName = "Test Tedarikçi" }
    };

    private void SetupLicenses(params License[] licenses)
    {
        var active = licenses.Where(l => l.IsActive).ToList();
        _licenseRepoMock.Setup(r => r.GetActiveWithDetailsAsync(It.IsAny<CancellationToken>()))
                        .ReturnsAsync(active);
    }

    [Fact]
    public async Task CheckAndNotify_30GunKalan_MailGonderilmeli()
    {
        SetupLicenses(MakeLicense(1, daysFromToday: 30));
        await _sut.RunCheckAsync();

        _emailMock.Verify(e => e.SendAsync(
            It.IsAny<string>(), It.Is<string>(s => s.Contains("30")), It.IsAny<string>(), It.IsAny<string>(), 1, null), Times.Once);
    }

    [Fact]
    public async Task CheckAndNotify_10GunKalan_MailGonderilmeli()
    {
        SetupLicenses(MakeLicense(2, daysFromToday: 10));
        await _sut.RunCheckAsync();

        _emailMock.Verify(e => e.SendAsync(
            It.IsAny<string>(), It.Is<string>(s => s.Contains("10")), It.IsAny<string>(), It.IsAny<string>(), 2, null), Times.Once);
    }

    [Fact]
    public async Task CheckAndNotify_1GunKalan_MailGonderilmeli()
    {
        SetupLicenses(MakeLicense(3, daysFromToday: 1));
        await _sut.RunCheckAsync();

        _emailMock.Verify(e => e.SendAsync(
            It.IsAny<string>(), It.Is<string>(s => s.Contains("1")), It.IsAny<string>(), It.IsAny<string>(), 3, null), Times.Once);
    }

    [Fact]
    public async Task CheckAndNotify_15GunKalan_MailGonderilmemeli()
    {
        SetupLicenses(MakeLicense(4, daysFromToday: 15));
        await _sut.RunCheckAsync();

        _emailMock.Verify(e => e.SendAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<int?>()), Times.Never);
    }

    [Fact]
    public async Task CheckAndNotify_SuresiDolmus_ExpiredMailGonderilmeli()
    {
        SetupLicenses(MakeLicense(5, daysFromToday: -1, expiredNotificationSent: false));
        await _sut.RunCheckAsync();

        _emailMock.Verify(e => e.SendAsync(
            It.IsAny<string>(), It.Is<string>(s => s.Contains("Expired") || s.Contains("Doldu")), It.IsAny<string>(), It.IsAny<string>(), 5, null), Times.Once);
    }

    [Fact]
    public async Task CheckAndNotify_SuresiDolmus_BildirimdeBildirilmislik_MailGonderilmemeli()
    {
        SetupLicenses(MakeLicense(6, daysFromToday: -1, expiredNotificationSent: true));
        await _sut.RunCheckAsync();

        _emailMock.Verify(e => e.SendAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<int?>()), Times.Never);
    }

    [Fact]
    public async Task CheckAndNotify_PasifLisans_MailGonderilmemeli()
    {
        SetupLicenses(MakeLicense(7, daysFromToday: 1, isActive: false));
        await _sut.RunCheckAsync();

        _emailMock.Verify(e => e.SendAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<int?>()), Times.Never);
    }

    [Fact]
    public async Task CheckAndNotify_MailGonderimiBasarisiz_ServisKazaYapmamali()
    {
        _emailMock.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<int?>()))
                  .ThrowsAsync(new Exception("SMTP hatası"));

        SetupLicenses(MakeLicense(8, daysFromToday: -1, expiredNotificationSent: false));

        var exception = await Record.ExceptionAsync(() => _sut.RunCheckAsync());
        Assert.Null(exception);

        // Başarısız gönderim de lisans ID'siyle denenmiş olmalı (mail_logs kaydı EXPIRED bayrağını türetir)
        _emailMock.Verify(e => e.SendAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), 8, null), Times.Once);
    }

    [Fact]
    public async Task CheckAndNotify_CokluLisans_HepsineMailGonderilmeli()
    {
        SetupLicenses(
            MakeLicense(9,  daysFromToday: 30),
            MakeLicense(10, daysFromToday: 10),
            MakeLicense(11, daysFromToday: 1)
        );

        await _sut.RunCheckAsync();

        _emailMock.Verify(e => e.SendAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<int?>()), Times.Exactly(3));
    }
}

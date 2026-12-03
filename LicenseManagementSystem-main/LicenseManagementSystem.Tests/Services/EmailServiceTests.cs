using LicenseManagementSystem.Services;
using Xunit;

namespace LicenseManagementSystem.Tests.Services;

/// <summary>
/// EmailService static şablon metodlarını test eder.
/// SMTP bağımlılığı olmadığı için InMemory veritabanı veya mock gerekmez.
/// </summary>
public class EmailServiceTests
{
    // ──────────────────────────────────────────────────────────────────────
    // WelcomeBody
    // ──────────────────────────────────────────────────────────────────────

    [Fact]
    public void WelcomeBody_MusteriAdiIcerik_Icermelidir()
    {
        var body = EmailService.WelcomeBody("Acme Ltd.");

        Assert.Contains("Acme Ltd.", body);
    }

    [Fact]
    public void WelcomeBody_TurkceVeIngilizceBaslik_Icermelidir()
    {
        var body = EmailService.WelcomeBody("Test");

        Assert.Contains("Hoş Geldiniz", body);
        Assert.Contains("Welcome", body);
    }

    [Fact]
    public void WelcomeBody_GeçerliHtmlDondurmelidir()
    {
        var body = EmailService.WelcomeBody("Test");

        Assert.Contains("<html", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("</html>", body, StringComparison.OrdinalIgnoreCase);
    }

    // ──────────────────────────────────────────────────────────────────────
    // ExpiryWarningBody
    // ──────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(30)]
    [InlineData(10)]
    [InlineData(1)]
    public void ExpiryWarningBody_KalanGunSayisi_Icermelidir(int daysLeft)
    {
        var body = EmailService.ExpiryWarningBody(
            "Acme Ltd.", "Microsoft", "AAA-BBB-CCC", "01 Ocak 2026", daysLeft);

        Assert.Contains(daysLeft.ToString(), body);
    }

    [Fact]
    public void ExpiryWarningBody_TedarikciVeAnahtar_Icermelidir()
    {
        var body = EmailService.ExpiryWarningBody(
            "Acme", "Oracle", "KEY-123", "15 Mart 2026", 10);

        Assert.Contains("Oracle", body);
        Assert.Contains("KEY-123", body);
    }

    [Fact]
    public void ExpiryWarningBody_1GunKalan_KirmiziRenkIcermelidir()
    {
        var body = EmailService.ExpiryWarningBody("A", "B", "C", "D", 1);

        // 1 günde kırmızı (#c62828) kullanılır
        Assert.Contains("#c62828", body);
    }

    [Fact]
    public void ExpiryWarningBody_10GunKalan_TurunculRenkIcermelidir()
    {
        var body = EmailService.ExpiryWarningBody("A", "B", "C", "D", 10);

        Assert.Contains("#e65100", body);
    }

    [Fact]
    public void ExpiryWarningBody_30GunKalan_MaviRenkIcermelidir()
    {
        var body = EmailService.ExpiryWarningBody("A", "B", "C", "D", 30);

        Assert.Contains("#1565c0", body);
    }

    [Fact]
    public void ExpiryWarningBody_1GunKalan_TekiPluralDegil()
    {
        var body = EmailService.ExpiryWarningBody("A", "B", "C", "D", 1);

        // "1 day" (tekil), "1 days" değil
        Assert.Contains("1 day", body);
        Assert.DoesNotContain("1 days", body);
    }

    // ──────────────────────────────────────────────────────────────────────
    // ExpiredBody
    // ──────────────────────────────────────────────────────────────────────

    [Fact]
    public void ExpiredBody_TurkceVeIngilizceDolduBaslik_Icermelidir()
    {
        var body = EmailService.ExpiredBody("Acme", "Adobe", "X-1", "01.01.2025");

        Assert.Contains("Süresi Doldu", body);
        Assert.Contains("Expired",      body);
    }

    [Fact]
    public void ExpiredBody_LisansAnahtari_Icermelidir()
    {
        var body = EmailService.ExpiredBody("Müşteri", "Tedarikçi", "LIC-999", "10.05.2025");

        Assert.Contains("LIC-999", body);
    }

    [Fact]
    public void ExpiredBody_KirmiziRenk_Icermelidir()
    {
        var body = EmailService.ExpiredBody("A", "B", "C", "D");

        Assert.Contains("#b71c1c", body);
    }

    // ──────────────────────────────────────────────────────────────────────
    // LicenseAssignedBody
    // ──────────────────────────────────────────────────────────────────────

    [Fact]
    public void LicenseAssignedBody_TumParametreler_Icermelidir()
    {
        var body = EmailService.LicenseAssignedBody(
            "Acme Ltd.", "Oracle", "ORC-2026", "01.01.2026", "01.01.2027");

        Assert.Contains("Acme Ltd.", body);
        Assert.Contains("Oracle",    body);
        Assert.Contains("ORC-2026",  body);
        Assert.Contains("01.01.2026", body);
        Assert.Contains("01.01.2027", body);
    }

    [Fact]
    public void LicenseAssignedBody_TurkceVeIngilizceBaslik_Icermelidir()
    {
        var body = EmailService.LicenseAssignedBody("A", "B", "C", "D", "E");

        Assert.Contains("Yeni Lisans Tanımlandı", body);
        Assert.Contains("New License Assigned",   body);
    }
}

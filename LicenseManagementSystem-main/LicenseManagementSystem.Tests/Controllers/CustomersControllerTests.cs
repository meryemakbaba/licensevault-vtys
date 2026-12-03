using LicenseManagementSystem.Controllers;
using LicenseManagementSystem.Data.Repositories;
using LicenseManagementSystem.Models;
using LicenseManagementSystem.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace LicenseManagementSystem.Tests.Controllers;

public class CustomersControllerTests
{
    private readonly Mock<ICustomerRepository> _repoMock;
    private readonly Mock<IEmailService>       _emailMock;
    private readonly CustomersController       _controller;

    public CustomersControllerTests()
    {
        _repoMock  = new Mock<ICustomerRepository>();
        _emailMock = new Mock<IEmailService>();

        _controller = new CustomersController(
            _repoMock.Object,
            _emailMock.Object,
            NullLogger<CustomersController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
    }

    [Fact]
    public async Task Index_TumMusterileriDondurmelidir()
    {
        _repoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Customer>
        {
            new() { CustomerId = 1, CustomerName = "Alpha Ltd.", ContactEmail = "a@a.com", IsActive = true },
            new() { CustomerId = 2, CustomerName = "Beta A.Ş.",  ContactEmail = "b@b.com", IsActive = true }
        });

        var result = await _controller.Index();

        var view  = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Customer>>(view.Model);
        Assert.Equal(2, model.Count);
    }

    [Fact]
    public async Task Details_NullId_NotFoundDondurmelidir()
    {
        var result = await _controller.Details(null);
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Details_YokId_NotFoundDondurmelidir()
    {
        _repoMock.Setup(r => r.GetByIdWithLicensesAsync(9999)).ReturnsAsync((Customer?)null);
        var result = await _controller.Details(9999);
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Details_GecerliId_ViewDondurmelidir()
    {
        var customer = new Customer { CustomerId = 5, CustomerName = "Gamma", ContactEmail = "g@g.com", IsActive = true };
        _repoMock.Setup(r => r.GetByIdWithLicensesAsync(5)).ReturnsAsync(customer);

        var result = await _controller.Details(5);

        var view  = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<Customer>(view.Model);
        Assert.Equal("Gamma", model.CustomerName);
    }

    [Fact]
    public void Create_Get_ViewDondurmelidir()
    {
        var result = _controller.Create();
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Create_Post_GecerliModel_IndexeYonlendirmelidir()
    {
        _repoMock.Setup(r => r.CreateAsync(It.IsAny<Customer>())).ReturnsAsync(1);
        var customer = new Customer { CustomerName = "  Delta Corp.  ", ContactEmail = " delta@corp.com ", IsActive = true };

        var result = await _controller.Create(customer);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(_controller.Index), redirect.ActionName);
        _repoMock.Verify(r => r.CreateAsync(It.IsAny<Customer>()), Times.Once);
    }

    [Fact]
    public async Task Create_Post_GecerliModel_AdiTrimlenmelidir()
    {
        Customer? captured = null;
        _repoMock.Setup(r => r.CreateAsync(It.IsAny<Customer>()))
                 .Callback<Customer>(c => captured = c)
                 .ReturnsAsync(1);

        var customer = new Customer { CustomerName = "  Spaces Inc.  ", ContactEmail = "  test@test.com  ", IsActive = true };
        await _controller.Create(customer);

        Assert.NotNull(captured);
        Assert.Equal("Spaces Inc.", captured!.CustomerName);
        Assert.Equal("test@test.com", captured.ContactEmail);
    }

    [Fact]
    public async Task Create_Post_GecerliModel_WelcomeMailGonderilmelidir()
    {
        _repoMock.Setup(r => r.CreateAsync(It.IsAny<Customer>())).ReturnsAsync(1);
        var customer = new Customer { CustomerName = "Epsilon A.Ş.", ContactEmail = "eps@eps.com", IsActive = true };

        await _controller.Create(customer);

        _emailMock.Verify(e => e.SendAsync(
            "eps@eps.com",
            It.Is<string>(s => s.Contains("Hoş Geldiniz") || s.Contains("Welcome")),
            It.IsAny<string>(),
            It.IsAny<string>(),
            null,
            1), Times.Once);
    }

    [Fact]
    public async Task Create_Post_MailGonderimiBasarisiz_YineDeKaydetmelidir()
    {
        _repoMock.Setup(r => r.CreateAsync(It.IsAny<Customer>())).ReturnsAsync(1);
        _emailMock.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<int?>()))
                  .ThrowsAsync(new Exception("SMTP bağlantı hatası"));

        var customer = new Customer { CustomerName = "Zeta Ltd.", ContactEmail = "z@z.com", IsActive = true };
        var result = await _controller.Create(customer);

        Assert.IsType<RedirectToActionResult>(result);
        _repoMock.Verify(r => r.CreateAsync(It.IsAny<Customer>()), Times.Once);
    }

    [Fact]
    public async Task Create_Post_EmailBos_MailGonderilmemelidir()
    {
        _repoMock.Setup(r => r.CreateAsync(It.IsAny<Customer>())).ReturnsAsync(1);
        var customer = new Customer { CustomerName = "NoEmail Corp.", ContactEmail = "", IsActive = true };

        await _controller.Create(customer);

        _emailMock.Verify(e => e.SendAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<int?>()), Times.Never);
    }

    [Fact]
    public async Task Create_Post_GecersizModel_ViewDondurmelidir()
    {
        _controller.ModelState.AddModelError("CustomerName", "Zorunlu");
        var customer = new Customer { ContactEmail = "x@x.com" };

        var result = await _controller.Create(customer);

        Assert.IsType<ViewResult>(result);
        _repoMock.Verify(r => r.CreateAsync(It.IsAny<Customer>()), Times.Never);
    }

    [Fact]
    public async Task Edit_Get_NullId_NotFoundDondurmelidir()
    {
        var result = await _controller.Edit(null);
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Edit_Get_GecerliId_ViewDondurmelidir()
    {
        var customer = new Customer { CustomerId = 3, CustomerName = "Eta Ltd.", ContactEmail = "e@e.com", IsActive = true };
        _repoMock.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(customer);

        var result = await _controller.Edit(3);

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<Customer>(view.Model);
    }

    [Fact]
    public async Task Edit_Post_GecerliModel_IndexeYonlendirmelidir()
    {
        var customer = new Customer { CustomerId = 4, CustomerName = "Theta Güncel", ContactEmail = "th@th.com", IsActive = true };
        _repoMock.Setup(r => r.UpdateAsync(It.IsAny<Customer>())).ReturnsAsync(true);

        var result = await _controller.Edit(4, customer);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(_controller.Index), redirect.ActionName);
    }

    [Fact]
    public async Task Edit_Post_GecersizModel_ViewDondurmelidir()
    {
        var customer = new Customer { CustomerId = 1, CustomerName = "X", ContactEmail = "x@x.com", IsActive = true };
        _controller.ModelState.AddModelError("CustomerName", "Zorunlu");

        var result = await _controller.Edit(1, customer);

        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Edit_Post_FarkliId_NotFoundDondurmelidir()
    {
        var customer = new Customer { CustomerId = 99, CustomerName = "Test", ContactEmail = "t@t.com", IsActive = true };
        var result = await _controller.Edit(1, customer);
        Assert.IsType<NotFoundResult>(result);
    }
}

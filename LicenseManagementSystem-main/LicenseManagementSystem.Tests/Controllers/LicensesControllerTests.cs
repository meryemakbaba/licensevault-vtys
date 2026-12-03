using LicenseManagementSystem.Controllers;
using LicenseManagementSystem.Data.Repositories;
using LicenseManagementSystem.Models;
using LicenseManagementSystem.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using Moq;
using Xunit;

namespace LicenseManagementSystem.Tests.Controllers;

public class LicensesControllerTests
{
    private readonly Mock<ILicenseRepository>  _licenseRepoMock;
    private readonly Mock<ICustomerRepository> _customerRepoMock;
    private readonly Mock<IProviderRepository> _providerRepoMock;
    private readonly Mock<IEmailService>       _emailMock;
    private readonly AppLocalizer              _localizer;

    public LicensesControllerTests()
    {
        _licenseRepoMock  = new Mock<ILicenseRepository>();
        _customerRepoMock = new Mock<ICustomerRepository>();
        _providerRepoMock = new Mock<IProviderRepository>();
        _emailMock        = new Mock<IEmailService>();

        _customerRepoMock.Setup(r => r.GetActiveForDropdownAsync()).ReturnsAsync(new List<Customer>
        {
            new() { CustomerId = 1, CustomerName = "Test Müşteri", ContactEmail = "t@t.com", IsActive = true }
        });
        _providerRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Provider>
        {
            new() { ProviderId = 1, ProviderName = "Test Tedarikçi" }
        });

        var httpContextMock = new Mock<IHttpContextAccessor>();
        httpContextMock.Setup(h => h.HttpContext).Returns(new DefaultHttpContext());
        _localizer = new AppLocalizer(httpContextMock.Object);
    }

    private LicensesController BuildController(string? startDate = null, string? endDate = null)
    {
        var formValues = new Dictionary<string, StringValues>
        {
            ["StartDate"] = startDate ?? DateTime.Today.ToString("yyyy-MM-dd"),
            ["EndDate"]   = endDate   ?? DateTime.Today.AddDays(30).ToString("yyyy-MM-dd")
        };
        var httpContext = new DefaultHttpContext();
        httpContext.Request.ContentType = "application/x-www-form-urlencoded";
        httpContext.Request.Form        = new FormCollection(formValues);

        return new LicensesController(
            _licenseRepoMock.Object,
            _customerRepoMock.Object,
            _providerRepoMock.Object,
            _emailMock.Object,
            NullLogger<LicensesController>.Instance,
            _localizer)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    [Fact]
    public async Task Index_TumLisanslariDondurmelidir()
    {
        _licenseRepoMock.Setup(r => r.GetAllWithDetailsAsync()).ReturnsAsync(new List<License>
        {
            new()
            {
                LicenseId = 1, CustomerId = 1, ProviderId = 1, ProductId = 1,
                LicenseKey = "L1", StartDate = DateTime.Today, EndDate = DateTime.Today.AddDays(30)
            }
        });

        var result = await BuildController().Index();

        var view  = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<License>>(view.Model);
        Assert.Single(model);
    }

    [Fact]
    public async Task Details_GecersizId_NotFoundDondurmelidir()
    {
        var result = await BuildController().Details(null);
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Details_YokId_NotFoundDondurmelidir()
    {
        _licenseRepoMock.Setup(r => r.GetByIdWithDetailsAsync(9999)).ReturnsAsync((License?)null);
        var result = await BuildController().Details(9999);
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Details_GecerliId_ViewDondurmelidir()
    {
        var license = new License
        {
            LicenseId = 2, CustomerId = 1, ProviderId = 1, ProductId = 1,
            LicenseKey = "L2", StartDate = DateTime.Today, EndDate = DateTime.Today.AddDays(30)
        };
        _licenseRepoMock.Setup(r => r.GetByIdWithDetailsAsync(2)).ReturnsAsync(license);

        var result = await BuildController().Details(2);

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<License>(view.Model);
    }

    [Fact]
    public async Task Create_Get_ViewDondurmelidir()
    {
        var result = await BuildController().Create();
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Create_Post_GecerliModel_IndexeYonlendirmelidir()
    {
        var start = DateTime.Today;
        var end   = DateTime.Today.AddDays(90);

        _licenseRepoMock.Setup(r => r.CreateAsync(It.IsAny<License>())).ReturnsAsync(10);
        _customerRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Customer { CustomerId = 1, CustomerName = "Test", ContactEmail = "t@t.com" });
        _providerRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(new Provider { ProviderId = 1, ProviderName = "Test Prov" });

        var controller = BuildController(start.ToString("yyyy-MM-dd"), end.ToString("yyyy-MM-dd"));
        var license = new License
        {
            CustomerId = 1,
            ProviderId = 1,
            ProductId  = 5,
            LicenseKey = "NEW-KEY",
            StartDate  = start,
            EndDate    = end,
            IsActive   = true
        };

        var result = await controller.Create(license);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(LicensesController.Index), redirect.ActionName);
        _licenseRepoMock.Verify(r => r.CreateAsync(It.IsAny<License>()), Times.Once);

        // Atama maili yeni lisansın ID'siyle loglanmalı; müşteri lisanstan türetildiği için customerId NULL
        _emailMock.Verify(e => e.SendAsync(
            "t@t.com", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), 10, null), Times.Once);
    }

    [Fact]
    public async Task Create_Post_GecersizModel_ViewDondurmelidir()
    {
        var controller = BuildController();
        controller.ModelState.AddModelError("LicenseKey", "Zorunlu alan");

        var license = new License
        {
            CustomerId = 1,
            ProviderId = 1,
            StartDate  = DateTime.Today,
            EndDate    = DateTime.Today.AddDays(30)
        };

        var result = await controller.Create(license);

        Assert.IsType<ViewResult>(result);
        _licenseRepoMock.Verify(r => r.CreateAsync(It.IsAny<License>()), Times.Never);
    }

    [Fact]
    public async Task Edit_Get_YokId_NotFoundDondurmelidir()
    {
        var result = await BuildController().Edit(null as int?);
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Edit_Get_GecerliId_ViewDondurmelidir()
    {
        var license = new License
        {
            LicenseId = 7, CustomerId = 1, ProviderId = 1, ProductId = 3,
            StartDate = DateTime.Today, EndDate = DateTime.Today.AddDays(30)
        };
        _licenseRepoMock.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(license);

        var result = await BuildController().Edit(7);

        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Delete_Post_GecerliId_IndexeYonlendirmelidir()
    {
        _licenseRepoMock.Setup(r => r.DeleteAsync(7)).ReturnsAsync(true);

        var result = await BuildController().DeleteConfirmed(7);

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(LicensesController.Index), redirect.ActionName);
        _licenseRepoMock.Verify(r => r.DeleteAsync(7), Times.Once);
    }
}

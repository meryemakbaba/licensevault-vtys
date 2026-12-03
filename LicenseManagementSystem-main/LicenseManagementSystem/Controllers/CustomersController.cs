using LicenseManagementSystem.Data.Repositories;
using LicenseManagementSystem.Models;
using LicenseManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;

namespace LicenseManagementSystem.Controllers
{
    [Authorize]
    public class CustomersController : Controller
    {
        private readonly ICustomerRepository _customerRepo;
        private readonly IEmailService _email;
        private readonly ILogger<CustomersController> _logger;

        public CustomersController(ICustomerRepository customerRepo, IEmailService email,
                                   ILogger<CustomersController> logger)
        {
            _customerRepo = customerRepo;
            _email        = email;
            _logger       = logger;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _customerRepo.GetAllAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var customer = await _customerRepo.GetByIdWithLicensesAsync(id.Value);
            if (customer == null) return NotFound();
            return View(customer);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("CustomerName,TaxNumber,ContactEmail,IsActive")] Customer customer)
        {
            customer.CustomerName = customer.CustomerName?.Trim() ?? "";
            customer.ContactEmail = customer.ContactEmail?.Trim() ?? "";
            customer.TaxNumber    = customer.TaxNumber?.Trim();

            if (ModelState.IsValid)
            {
                var newCustomerId = await _customerRepo.CreateAsync(customer);

                // Hoş geldin maili gönder
                if (!string.IsNullOrWhiteSpace(customer.ContactEmail))
                {
                    try
                    {
                        var subject = "[LicenseVault] Hoş Geldiniz / Welcome";
                        var body    = EmailService.WelcomeBody(customer.CustomerName);
                        await _email.SendAsync(customer.ContactEmail, subject, body,
                            "Hoş Geldiniz / Welcome",
                            customerId: newCustomerId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Hoş geldin maili gönderilemedi → {Email}", customer.ContactEmail);
                    }
                }

                return RedirectToAction(nameof(Index));
            }
            return View(customer);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var customer = await _customerRepo.GetByIdAsync(id.Value);
            if (customer == null) return NotFound();
            return View(customer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("CustomerId,CustomerName,TaxNumber,ContactEmail,IsActive")] Customer customer)
        {
            if (id != customer.CustomerId) return NotFound();

            customer.CustomerName = customer.CustomerName?.Trim() ?? "";
            customer.ContactEmail = customer.ContactEmail?.Trim() ?? "";
            customer.TaxNumber    = customer.TaxNumber?.Trim();

            if (ModelState.IsValid)
            {
                var updated = await _customerRepo.UpdateAsync(customer);
                if (!updated) return NotFound();
                return RedirectToAction(nameof(Index));
            }
            return View(customer);
        }

        public async Task<IActionResult> ExportToExcel()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            var customers = await _customerRepo.GetAllAsync();

            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("Müşteriler");

            ws.Cells[1, 1].Value = "Müşteri Adı";
            ws.Cells[1, 2].Value = "E-posta";
            ws.Cells[1, 3].Value = "Durum";

            using (var hdr = ws.Cells[1, 1, 1, 3])
            {
                hdr.Style.Font.Bold = true;
                hdr.Style.Font.Size = 11;
                hdr.Style.Fill.PatternType = ExcelFillStyle.Solid;
                hdr.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(6, 20, 39));
                hdr.Style.Font.Color.SetColor(Color.FromArgb(216, 182, 118));
                hdr.Style.Border.Bottom.Style = ExcelBorderStyle.Medium;
                hdr.Style.Border.Bottom.Color.SetColor(Color.FromArgb(216, 182, 118));
            }

            for (int i = 0; i < customers.Count; i++)
            {
                var row = i + 2;
                ws.Cells[row, 1].Value = customers[i].CustomerName;
                ws.Cells[row, 2].Value = customers[i].ContactEmail;
                ws.Cells[row, 3].Value = customers[i].IsActive ? "Aktif" : "Pasif";

                if (i % 2 == 1)
                {
                    using var rowRange = ws.Cells[row, 1, row, 3];
                    rowRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    rowRange.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(13, 34, 63));
                }

                ws.Cells[row, 3].Style.Font.Color.SetColor(
                    customers[i].IsActive
                        ? Color.FromArgb(46, 125, 94)
                        : Color.FromArgb(184, 64, 64));
                ws.Cells[row, 3].Style.Font.Bold = true;
            }

            ws.Cells.AutoFitColumns(10, 60);

            var bytes = await package.GetAsByteArrayAsync();
            var fileName = $"Musteriler_{DateTime.Today:yyyyMMdd}.xlsx";
            return File(bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var customer = await _customerRepo.GetByIdAsync(id.Value);
            if (customer == null) return NotFound();
            return View(customer);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var customer = await _customerRepo.GetByIdAsync(id);
            if (customer != null)
            {
                if (await _customerRepo.HasActiveLicensesAsync(id))
                {
                    TempData["DeleteError"] = "Bu müşterinin aktif lisansları var. Önce lisansları silin veya pasife alın. / This customer has active licenses. Please delete or deactivate them first.";
                    return RedirectToAction(nameof(Delete), new { id });
                }
                if (await _customerRepo.HasAnyLicensesAsync(id))
                {
                    TempData["DeleteError"] = "Bu müşteriye bağlı geçmiş lisans kayıtları bulunduğu için silinemiyor (FK RESTRICT). Önce bağlı lisansları silin. / Cannot delete because historical license records reference this customer.";
                    return RedirectToAction(nameof(Delete), new { id });
                }
                await _customerRepo.DeleteAsync(id);
            }
            return RedirectToAction(nameof(Index));
        }
    }
}

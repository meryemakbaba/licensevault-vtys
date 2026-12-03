using System.Drawing;
using System.Security.Claims;
using LicenseManagementSystem.Data.Repositories;
using LicenseManagementSystem.Models;
using LicenseManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace LicenseManagementSystem.Controllers
{
    [Authorize]
    public class LicensesController : Controller
    {
        private readonly ILicenseRepository _licenseRepo;
        private readonly ICustomerRepository _customerRepo;
        private readonly IProviderRepository _providerRepo;
        private readonly IEmailService _email;
        private readonly ILogger<LicensesController> _logger;
        private readonly AppLocalizer _localizer;

        public LicensesController(
            ILicenseRepository licenseRepo,
            ICustomerRepository customerRepo,
            IProviderRepository providerRepo,
            IEmailService email,
            ILogger<LicensesController> logger,
            AppLocalizer localizer)
        {
            _licenseRepo  = licenseRepo;
            _customerRepo = customerRepo;
            _providerRepo = providerRepo;
            _email        = email;
            _logger       = logger;
            _localizer    = localizer;
        }

        private async Task SetLicenseViewDataAsync(int? selectedCustomer = null, int? selectedProvider = null)
        {
            var customers = await _customerRepo.GetActiveForDropdownAsync();
            var providers = await _providerRepo.GetAllAsync();

            ViewData["CustomerId"] = new SelectList(customers, "CustomerId", "CustomerName", selectedCustomer);
            ViewData["ProviderId"] = new SelectList(providers, "ProviderId", "ProviderName", selectedProvider);
        }

        private void ValidateLicenseDates(License license, bool checkPastEndDate = false)
        {
            if (string.IsNullOrWhiteSpace(Request.Form["StartDate"]) || Request.Form["StartDate"] == "0001-01-01")
            {
                ModelState.Remove("StartDate");
                ModelState.AddModelError("StartDate", _localizer["Val_Required"]);
            }
            if (string.IsNullOrWhiteSpace(Request.Form["EndDate"]) || Request.Form["EndDate"] == "0001-01-01")
            {
                ModelState.Remove("EndDate");
                ModelState.AddModelError("EndDate", _localizer["Val_Required"]);
            }
            if (license.StartDate != default && license.EndDate != default && license.StartDate >= license.EndDate)
                ModelState.AddModelError("EndDate", _localizer["Lic_DateRangeError"]);

            if (checkPastEndDate && license.EndDate != default && license.EndDate.Date < DateTime.Today)
                ModelState.AddModelError("EndDate", _localizer["Lic_DatePastError"]);
        }

        public async Task<IActionResult> Index()
        {
            var licenses = await _licenseRepo.GetAllWithDetailsAsync();
            return View(licenses);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var license = await _licenseRepo.GetByIdWithDetailsAsync(id.Value);
            if (license == null) return NotFound();
            return View(license);
        }

        public async Task<IActionResult> Create()
        {
            await SetLicenseViewDataAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("CustomerId,ProviderId,ProductId,LicenseKey,SeatCount,StartDate,EndDate,IsActive")] License license)
        {
            ValidateLicenseDates(license, checkPastEndDate: true);

            if (license.ProductId == null || license.ProductId == 0)
            {
                ModelState.Remove("ProductId");
                ModelState.AddModelError("ProductId", _localizer["Lic_ProductRequired"]);
            }

            if (ModelState.IsValid)
            {
                var uidStr = User?.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(uidStr, out var uid))
                    license.CreatedByUserId = uid;

                var newLicenseId = await _licenseRepo.CreateAsync(license);

                try
                {
                    var customer = await _customerRepo.GetByIdAsync(license.CustomerId);
                    var provider = await _providerRepo.GetByIdAsync(license.ProviderId);

                    if (customer != null && provider != null && !string.IsNullOrWhiteSpace(customer.ContactEmail))
                    {
                        var subject = $"[LicenseVault] Yeni Lisans / New License — {provider.ProviderName}";
                        var body    = EmailService.LicenseAssignedBody(
                            customer.CustomerName,
                            provider.ProviderName,
                            string.IsNullOrEmpty(license.LicenseKey) ? "—" : license.LicenseKey,
                            license.StartDate.ToString("dd.MM.yyyy"),
                            license.EndDate.ToString("dd.MM.yyyy"));

                        await _email.SendAsync(customer.ContactEmail, subject, body,
                            $"Lisans Atandı / License Assigned — {provider.ProviderName}",
                            licenseId: newLicenseId);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Lisans atama maili gönderilemedi.");
                }

                return RedirectToAction(nameof(Index));
            }
            await SetLicenseViewDataAsync(license.CustomerId, license.ProviderId);
            return View(license);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var license = await _licenseRepo.GetByIdAsync(id.Value);
            if (license == null) return NotFound();

            await SetLicenseViewDataAsync(license.CustomerId, license.ProviderId);
            return View(license);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("LicenseId,CustomerId,ProviderId,ProductId,LicenseKey,SeatCount,StartDate,EndDate,IsActive")] License license)
        {
            if (id != license.LicenseId) return NotFound();

            ValidateLicenseDates(license, checkPastEndDate: false);

            if (license.ProductId == null || license.ProductId == 0)
            {
                ModelState.Remove("ProductId");
                ModelState.AddModelError("ProductId", _localizer["Lic_ProductRequired"]);
            }

            if (ModelState.IsValid)
            {
                var updated = await _licenseRepo.UpdateAsync(license);
                if (!updated) return NotFound();
                return RedirectToAction(nameof(Index));
            }
            await SetLicenseViewDataAsync(license.CustomerId, license.ProviderId);
            return View(license);
        }

        public async Task<IActionResult> ExportToExcel()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            var licenses = await _licenseRepo.GetAllWithDetailsAsync();

            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("Lisanslar");

            ws.Cells[1, 1].Value = "Müşteri";
            ws.Cells[1, 2].Value = "Tedarikçi";
            ws.Cells[1, 3].Value = "Ürün";
            ws.Cells[1, 4].Value = "Lisans Anahtarı";
            ws.Cells[1, 5].Value = "Başlangıç";
            ws.Cells[1, 6].Value = "Bitiş";
            ws.Cells[1, 7].Value = "Durum";

            using (var hdr = ws.Cells[1, 1, 1, 7])
            {
                hdr.Style.Font.Bold = true;
                hdr.Style.Font.Size = 11;
                hdr.Style.Fill.PatternType = ExcelFillStyle.Solid;
                hdr.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(6, 20, 39));
                hdr.Style.Font.Color.SetColor(Color.FromArgb(216, 182, 118));
                hdr.Style.Border.Bottom.Style = ExcelBorderStyle.Medium;
                hdr.Style.Border.Bottom.Color.SetColor(Color.FromArgb(216, 182, 118));
            }

            for (int i = 0; i < licenses.Count; i++)
            {
                var l   = licenses[i];
                var row = i + 2;

                ws.Cells[row, 1].Value = l.Customer?.CustomerName ?? "—";
                ws.Cells[row, 2].Value = l.Provider?.ProviderName ?? "—";
                ws.Cells[row, 3].Value = l.Product?.Name ?? "—";
                ws.Cells[row, 4].Value = string.IsNullOrEmpty(l.LicenseKey) ? "—" : l.LicenseKey;
                ws.Cells[row, 5].Value = l.StartDate.ToString("dd.MM.yyyy");
                ws.Cells[row, 6].Value = l.EndDate.ToString("dd.MM.yyyy");
                ws.Cells[row, 7].Value = l.IsActive ? "Aktif" : "Pasif";

                if (i % 2 == 1)
                {
                    using var rowRange = ws.Cells[row, 1, row, 7];
                    rowRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    rowRange.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(13, 34, 63));
                }

                ws.Cells[row, 7].Style.Font.Color.SetColor(
                    l.IsActive ? Color.FromArgb(46, 125, 94) : Color.FromArgb(184, 64, 64));
                ws.Cells[row, 7].Style.Font.Bold = true;

                var daysLeft = (l.EndDate - DateTime.Today).Days;
                if (daysLeft < 0)
                    ws.Cells[row, 6].Style.Font.Color.SetColor(Color.FromArgb(184, 64, 64));
                else if (daysLeft <= 30)
                    ws.Cells[row, 6].Style.Font.Color.SetColor(Color.FromArgb(230, 168, 23));
            }

            ws.Cells.AutoFitColumns(10, 60);

            var bytes = await package.GetAsByteArrayAsync();
            var fileName = $"Lisanslar_{DateTime.Today:yyyyMMdd}.xlsx";
            return File(bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var license = await _licenseRepo.GetByIdWithDetailsAsync(id.Value);
            if (license == null) return NotFound();
            return View(license);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _licenseRepo.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}

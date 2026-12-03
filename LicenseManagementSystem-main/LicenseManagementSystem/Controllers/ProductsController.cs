using LicenseManagementSystem.Data.Repositories;
using LicenseManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LicenseManagementSystem.Controllers
{
    [Authorize]
    public class ProductsController : Controller
    {
        private readonly IProductRepository _productRepo;
        private readonly IProviderRepository _providerRepo;

        public ProductsController(IProductRepository productRepo, IProviderRepository providerRepo)
        {
            _productRepo  = productRepo;
            _providerRepo = providerRepo;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _productRepo.GetAllWithProviderAsync());
        }

        public async Task<IActionResult> Create()
        {
            ViewData["ProviderId"] = new SelectList(await _providerRepo.GetAllAsync(), "ProviderId", "ProviderName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Category,AnnualListPrice,Description,ProviderId")] Product product)
        {
            product.Name        = product.Name?.Trim() ?? "";
            product.Description = product.Description?.Trim();

            if (ModelState.IsValid)
            {
                await _productRepo.CreateAsync(product);
                return RedirectToAction(nameof(Index));
            }
            ViewData["ProviderId"] = new SelectList(await _providerRepo.GetAllAsync(), "ProviderId", "ProviderName", product.ProviderId);
            return View(product);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var product = await _productRepo.GetByIdAsync(id.Value);
            if (product == null) return NotFound();
            ViewData["ProviderId"] = new SelectList(await _providerRepo.GetAllAsync(), "ProviderId", "ProviderName", product.ProviderId);
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ProductId,Name,Category,AnnualListPrice,Description,ProviderId")] Product product)
        {
            if (id != product.ProductId) return NotFound();

            product.Name        = product.Name?.Trim() ?? "";
            product.Description = product.Description?.Trim();

            if (ModelState.IsValid)
            {
                var updated = await _productRepo.UpdateAsync(product);
                if (!updated) return NotFound();
                return RedirectToAction(nameof(Index));
            }
            ViewData["ProviderId"] = new SelectList(await _providerRepo.GetAllAsync(), "ProviderId", "ProviderName", product.ProviderId);
            return View(product);
        }

        /// <summary>
        /// Lisans Create/Edit sayfasındaki cascading dropdown için JSON endpoint.
        /// GET /Products/ByProvider/5
        /// </summary>
        [HttpGet]
        public async Task<JsonResult> ByProvider(int id)
        {
            var products = await _productRepo.GetByProviderAsync(id);
            return Json(products.Select(p => new { p.ProductId, p.Name }));
        }
    }
}

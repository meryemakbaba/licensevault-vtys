using LicenseManagementSystem.Data.Repositories;
using LicenseManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManagementSystem.Controllers
{
    [Authorize]
    public class ProvidersController : Controller
    {
        private readonly IProviderRepository _providerRepo;

        public ProvidersController(IProviderRepository providerRepo)
        {
            _providerRepo = providerRepo;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _providerRepo.GetAllAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var provider = await _providerRepo.GetByIdWithLicensesAsync(id.Value);
            if (provider == null) return NotFound();
            return View(provider);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ProviderName,SupportEmail,Website,Description")] Provider provider)
        {
            provider.ProviderName = provider.ProviderName?.Trim() ?? "";
            provider.Description  = provider.Description?.Trim();

            if (ModelState.IsValid)
            {
                await _providerRepo.CreateAsync(provider);
                return RedirectToAction(nameof(Index));
            }
            return View(provider);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var provider = await _providerRepo.GetByIdAsync(id.Value);
            if (provider == null) return NotFound();
            return View(provider);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ProviderId,ProviderName,SupportEmail,Website,Description")] Provider provider)
        {
            if (id != provider.ProviderId) return NotFound();

            provider.ProviderName = provider.ProviderName?.Trim() ?? "";
            provider.Description  = provider.Description?.Trim();

            if (ModelState.IsValid)
            {
                var updated = await _providerRepo.UpdateAsync(provider);
                if (!updated) return NotFound();
                return RedirectToAction(nameof(Index));
            }
            return View(provider);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var provider = await _providerRepo.GetByIdAsync(id.Value);
            if (provider == null) return NotFound();
            return View(provider);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var provider = await _providerRepo.GetByIdAsync(id);
            if (provider != null)
            {
                if (await _providerRepo.HasActiveLicensesAsync(id))
                {
                    TempData["DeleteError"] = "Bu tedarikçinin aktif lisansları var. Önce lisansları silin veya pasife alın. / This provider has active licenses. Please delete or deactivate them first.";
                    return RedirectToAction(nameof(Delete), new { id });
                }
                if (await _providerRepo.HasProductsAsync(id))
                {
                    TempData["DeleteError"] = "Bu tedarikçiye bağlı ürünler bulunduğu için silinemiyor (FK RESTRICT). Önce bağlı ürünleri kaldırın. / Cannot delete because products reference this provider.";
                    return RedirectToAction(nameof(Delete), new { id });
                }
                await _providerRepo.DeleteAsync(id);
            }
            return RedirectToAction(nameof(Index));
        }
    }
}

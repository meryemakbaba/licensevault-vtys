using LicenseManagementSystem.Data.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManagementSystem.Controllers
{
    [Authorize]
    public class ReportsController : Controller
    {
        private readonly IVtysReportsRepository _reportsRepo;

        public ReportsController(IVtysReportsRepository reportsRepo)
        {
            _reportsRepo = reportsRepo;
        }

        public async Task<IActionResult> Index()
        {
            var reports = await _reportsRepo.GetAllReportsAsync();
            return View(reports);
        }
    }
}

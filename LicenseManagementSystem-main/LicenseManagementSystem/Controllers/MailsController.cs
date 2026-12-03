using LicenseManagementSystem.Data.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManagementSystem.Controllers
{
    [Authorize]
    public class MailsController : Controller
    {
        private readonly IMailLogRepository _mailLogRepo;

        public MailsController(IMailLogRepository mailLogRepo)
        {
            _mailLogRepo = mailLogRepo;
        }

        // GET: /Mails
        public async Task<IActionResult> Index()
        {
            var viewModels = await _mailLogRepo.GetAllWithCustomerAsync();
            return View(viewModels);
        }

        // GET: /Mails/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var vm = await _mailLogRepo.GetByIdWithCustomerAsync(id.Value);
            if (vm == null) return NotFound();

            return View(vm);
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.PL.Controllers
{
    // TODO (after Malak's Identity module is merged): [Authorize(Roles = "Pharmacist,Admin")]
    public class PharmacyDashboardController : Controller
    {
        private readonly IPharmacyDashboardService _dashboardService;
        private readonly ICurrentUserService _currentUser;

        public PharmacyDashboardController(IPharmacyDashboardService dashboardService, ICurrentUserService currentUser)
        {
            _dashboardService = dashboardService;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await _dashboardService.GetDashboardAsync(_currentUser.GetCurrentUserId());
            if (model == null)
            {
                TempData["ErrorMessage"] = "No active pharmacy is linked to your account.";
                return RedirectToAction("Index", "Home");
            }
            return View(model);
        }
    }
}

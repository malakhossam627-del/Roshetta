using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.PL.Controllers
{
    // The central pharmacy dashboard. The division document puts it on /Admin; the older
    // /PharmacyDashboard address is kept so existing links and the sidebar keep working.
    [Authorize(Roles = "Pharmacist,Admin")]
    [Route("Admin")]
    [Route("PharmacyDashboard")]
    public class PharmacyDashboardController : Controller
    {
        private readonly IPharmacyDashboardService _dashboardService;
        private readonly ICurrentUserService _currentUser;

        public PharmacyDashboardController(IPharmacyDashboardService dashboardService, ICurrentUserService currentUser)
        {
            _dashboardService = dashboardService;
            _currentUser = currentUser;
        }

        [HttpGet("")]
        [HttpGet("Index")]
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

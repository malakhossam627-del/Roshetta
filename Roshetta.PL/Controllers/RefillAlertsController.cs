using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.Services.Medication;

namespace Roshetta.PL.Controllers
{
    public class RefillAlertsController : MedicationControllerBase
    {
        private readonly IRefillAlertService _alerts;
        public RefillAlertsController(IRefillAlertService alerts) => _alerts = alerts;

        public async Task<IActionResult> Index() => View(await _alerts.GetPendingAsync(CurrentUserId));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Dismiss(int id)
        {
            await _alerts.DismissAsync(CurrentUserId, id);
            return RedirectToAction(nameof(Index));
        }
    }
}

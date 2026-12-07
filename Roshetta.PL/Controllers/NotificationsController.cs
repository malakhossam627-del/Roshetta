using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.Services.Medication;

namespace Roshetta.PL.Controllers
{
    public class NotificationsController : MedicationControllerBase
    {
        private readonly INotificationService _notifications;
        public NotificationsController(INotificationService notifications) => _notifications = notifications;

        public async Task<IActionResult> Index() => View(await _notifications.GetAllAsync(CurrentUserId));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            await _notifications.MarkAsReadAsync(CurrentUserId, id);
            return RedirectToAction(nameof(Index));
        }
    }
}

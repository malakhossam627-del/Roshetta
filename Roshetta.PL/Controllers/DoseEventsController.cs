using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.Services.Medication;

namespace Roshetta.PL.Controllers
{
    public class DoseEventsController : MedicationControllerBase
    {
        private readonly IDoseEventService _doses;
        public DoseEventsController(IDoseEventService doses) => _doses = doses;

        public async Task<IActionResult> Today(DateTime? date) => View(await _doses.GetDayAsync(CurrentUserId, date));

        public async Task<IActionResult> History() => View(await _doses.GetHistoryAsync(CurrentUserId));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkTaken(int id)
        {
            await _doses.MarkTakenAsync(CurrentUserId, id);
            return RedirectToAction(nameof(Today));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Skip(int id)
        {
            await _doses.SkipAsync(CurrentUserId, id);
            return RedirectToAction(nameof(Today));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Snooze(int id)
        {
            await _doses.SnoozeAsync(CurrentUserId, id, 10);
            return RedirectToAction(nameof(Today));
        }
    }
}

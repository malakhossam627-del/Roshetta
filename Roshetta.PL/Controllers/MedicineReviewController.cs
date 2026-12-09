using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.PL.Controllers
{
    [Authorize(Roles = "Pharmacist,Admin")]
    public class MedicineReviewController : Controller
    {
        private readonly IMedicineReviewService _reviewService;
        private readonly ICurrentUserService _currentUser;

        public MedicineReviewController(IMedicineReviewService reviewService, ICurrentUserService currentUser)
        {
            _reviewService = reviewService;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? status = "Pending")
        {
            ViewBag.Status = status ?? "Pending";
            var queue = await _reviewService.GetQueueAsync(status);
            return View(queue);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var medicine = await _reviewService.GetDetailsAsync(id);
            if (medicine == null)
            {
                TempData["ErrorMessage"] = "Medicine not found.";
                return RedirectToAction(nameof(Index));
            }
            return View(medicine);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var (success, message) = await _reviewService.ApproveAsync(_currentUser.GetCurrentUserId(), id);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string? reason)
        {
            var (success, message) = await _reviewService.RejectAsync(_currentUser.GetCurrentUserId(), id, reason);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}

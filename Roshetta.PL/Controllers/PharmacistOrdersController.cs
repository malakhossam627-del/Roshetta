using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.DTOs;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.PL.Controllers
{
    [Authorize(Roles = "Pharmacist,Admin")]
    public class PharmacistOrdersController : Controller
    {
        private readonly IPharmacistOrderService _orderService;
        private readonly ICurrentUserService _currentUser;

        public PharmacistOrdersController(IPharmacistOrderService orderService, ICurrentUserService currentUser)
        {
            _orderService = orderService;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? filter = "All", string? search = null)
        {
            var orders = await _orderService.GetOrdersAsync(_currentUser.GetCurrentUserId(), filter, search);
            ViewBag.Filter = filter ?? "All";
            ViewBag.Search = search;
            return View(orders);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var order = await _orderService.GetDetailsAsync(_currentUser.GetCurrentUserId(), id);
            if (order == null)
            {
                TempData["ErrorMessage"] = "Order not found.";
                return RedirectToAction(nameof(Index));
            }
            return View(order);
        }

        // Rx review screen: approve or reject with a reason
        [HttpGet]
        public async Task<IActionResult> Review(int id)
        {
            var order = await _orderService.GetDetailsAsync(_currentUser.GetCurrentUserId(), id);
            if (order == null)
            {
                TempData["ErrorMessage"] = "Order not found.";
                return RedirectToAction(nameof(Index));
            }
            if (!order.RequiresRxReview)
            {
                TempData["ErrorMessage"] = "This order is not waiting for prescription review.";
                return RedirectToAction(nameof(Details), new { id });
            }
            return View(order);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var (success, message) = await _orderService.ApproveAsync(_currentUser.GetCurrentUserId(), id);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return success ? RedirectToAction(nameof(Index), new { filter = "Review" }) : RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(RejectOrderDto dto)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                                           ?? "Please give a reason.";
                return RedirectToAction(nameof(Review), new { id = dto.OrderId });
            }

            var (success, message) = await _orderService.RejectAsync(_currentUser.GetCurrentUserId(), dto.OrderId, dto.Reason);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return success ? RedirectToAction(nameof(Index), new { filter = "Review" }) : RedirectToAction(nameof(Details), new { id = dto.OrderId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string newStatus, string? notes)
        {
            if (string.IsNullOrWhiteSpace(newStatus))
            {
                TempData["ErrorMessage"] = "Please select a valid order status.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var (success, message) = await _orderService.UpdateStatusAsync(_currentUser.GetCurrentUserId(), id, newStatus.Trim(), notes);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.DTOs;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.PL.Controllers
{
    // Stock and prices belong to the pharmacy the signed-in pharmacist works at.
    [Authorize(Roles = "Pharmacist,Admin")]
    public class InventoryController : Controller
    {
        private readonly IInventoryService _inventoryService;
        private readonly ICurrentUserService _currentUser;

        public InventoryController(IInventoryService inventoryService, ICurrentUserService currentUser)
        {
            _inventoryService = inventoryService;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? filter = "All")
        {
            var model = await _inventoryService.GetInventoryAsync(_currentUser.GetCurrentUserId(), search, filter);
            return View(model);
        }

        // The restock queue: everything at or below the low-stock threshold, out-of-stock first.
        [HttpGet]
        public async Task<IActionResult> LowStock()
        {
            var model = await _inventoryService.GetLowStockAsync(_currentUser.GetCurrentUserId());
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditStock(int id)
        {
            var item = await _inventoryService.GetItemAsync(_currentUser.GetCurrentUserId(), id);
            if (item == null)
            {
                TempData["ErrorMessage"] = "Inventory item not found.";
                return RedirectToAction(nameof(Index));
            }
            return View(item);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStock(UpdateStockDto dto, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                                           ?? "Invalid stock value.";
                return RedirectToAction(nameof(EditStock), new { id = dto.InventoryId });
            }

            var (success, message) = await _inventoryService.UpdateStockAsync(_currentUser.GetCurrentUserId(), dto);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            if (!success) return RedirectToAction(nameof(EditStock), new { id = dto.InventoryId });
            // The restock queue sends the user back to itself; every other screen returns to the list.
            return RedirectToAction(Url.IsLocalUrl(returnUrl) && returnUrl!.Contains("LowStock", StringComparison.OrdinalIgnoreCase)
                ? nameof(LowStock)
                : nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePrice(UpdatePriceDto dto)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                                           ?? "Invalid price.";
                return RedirectToAction(nameof(EditStock), new { id = dto.InventoryId });
            }

            var (success, message) = await _inventoryService.UpdatePriceAsync(_currentUser.GetCurrentUserId(), dto);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(EditStock), new { id = dto.InventoryId });
        }
    }
}

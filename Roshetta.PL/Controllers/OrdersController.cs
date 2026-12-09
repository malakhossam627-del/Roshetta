using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data.Contexts;
using Roshetta.BLL.DTOs;
using Roshetta.BLL.Services.Interfaces;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Roshetta.PL.Controllers
{
    public class OrdersController : Controller
    {
        private readonly IOrderService _orderService;
        private readonly ICurrentUserService _currentUserService;
        private readonly RoshettaDbContext _context;

        public OrdersController(
            IOrderService orderService,
            ICurrentUserService currentUserService,
            RoshettaDbContext context)
        {
            _orderService = orderService;
            _currentUserService = currentUserService;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? status = "All")
        {
            var userId = _currentUserService.GetCurrentUserId();
            var orders = await _orderService.GetUserOrdersAsync(userId, status);
            ViewBag.ActiveFilter = status ?? "All";
            return View(orders);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = _currentUserService.GetCurrentUserId();
            var order = await _orderService.GetOrderDetailsAsync(id, userId);

            if (order == null)
            {
                TempData["ErrorMessage"] = "Order not found or you do not have permission to view it.";
                return RedirectToAction(nameof(Index));
            }

            return View(order);
        }

        [HttpGet]
        public async Task<IActionResult> Track(int id)
        {
            var userId = _currentUserService.GetCurrentUserId();
            var trackingInfo = await BuildLiveTrackingAsync(id, userId);

            if (trackingInfo == null)
            {
                TempData["ErrorMessage"] = "Order tracking information not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(trackingInfo);
        }

        [HttpGet]
        public async Task<IActionResult> TrackStatus(int id)
        {
            var userId = _currentUserService.GetCurrentUserId();
            var trackingInfo = await BuildLiveTrackingAsync(id, userId);

            if (trackingInfo == null)
            {
                return NotFound();
            }

            var latestHistory = await _context.OrderStatusHistories
                .AsNoTracking()
                .Where(h => h.OrderId == id)
                .OrderByDescending(h => h.ChangedAt)
                .FirstOrDefaultAsync();

            return Json(new
            {
                orderId = trackingInfo.OrderId,
                orderNumber = trackingInfo.OrderNumber,
                currentStatus = trackingInfo.CurrentStatus,
                estimatedDelivery = trackingInfo.EstimatedDelivery,
                updatedAtDisplay = (latestHistory?.ChangedAt ?? trackingInfo.OrderDate).ToLocalTime().ToString("dd MMM yyyy, hh:mm:ss tt"),
                latestNotes = latestHistory?.Notes,
                steps = trackingInfo.Steps.Select(s => new
                {
                    stepKey = s.StepKey,
                    title = s.Title,
                    description = s.Description,
                    timestampDisplay = s.Timestamp.HasValue ? s.Timestamp.Value.ToLocalTime().ToString("dd MMM yyyy, hh:mm tt") : null,
                    isCompleted = s.IsCompleted,
                    isCurrent = s.IsCurrent,
                    iconClass = s.IconClass
                })
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reorder(int id)
        {
            var userId = _currentUserService.GetCurrentUserId();
            var result = await _orderService.ReorderAsync(id, userId);

            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction("Index", "Cart");
            }

            TempData["ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task<OrderTrackingDto?> BuildLiveTrackingAsync(int orderId, int userId)
        {
            var trackingInfo = await _orderService.GetOrderTrackingAsync(orderId, userId);
            if (trackingInfo == null) return null;

            var histories = await _context.OrderStatusHistories
                .AsNoTracking()
                .Where(h => h.OrderId == orderId)
                .OrderBy(h => h.ChangedAt)
                .ToListAsync();

            var latestByStatus = histories
                .GroupBy(h => h.Status, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(h => h.ChangedAt).First(), StringComparer.OrdinalIgnoreCase);

            // Surface pharmacist notes and exact timestamps from OrderStatusHistory
            foreach (var step in trackingInfo.Steps)
            {
                if (latestByStatus.TryGetValue(step.StepKey, out var h))
                {
                    step.Timestamp = h.ChangedAt;
                    if (!string.IsNullOrWhiteSpace(h.Notes))
                    {
                        step.Description = h.Notes;
                    }
                }
            }

            // Ensure Cancelled / Rejected orders show accurate terminal state instead of reverting to Placed
            var isTerminalNegative = string.Equals(trackingInfo.CurrentStatus, "Cancelled", StringComparison.OrdinalIgnoreCase)
                                  || string.Equals(trackingInfo.CurrentStatus, "Rejected", StringComparison.OrdinalIgnoreCase);

            if (isTerminalNegative)
            {
                foreach (var step in trackingInfo.Steps)
                {
                    var reached = latestByStatus.ContainsKey(step.StepKey) || step.StepKey == "Placed";
                    step.IsCompleted = reached;
                    step.IsCurrent = false;
                }

                latestByStatus.TryGetValue(trackingInfo.CurrentStatus, out var terminalEntry);
                var terminalTime = terminalEntry?.ChangedAt ?? histories.LastOrDefault()?.ChangedAt ?? DateTime.UtcNow;

                trackingInfo.Steps.Add(new TrackingStepDto
                {
                    StepKey = trackingInfo.CurrentStatus,
                    Title = string.Equals(trackingInfo.CurrentStatus, "Rejected", StringComparison.OrdinalIgnoreCase)
                        ? "Prescription Rejected"
                        : "Order Cancelled",
                    Description = !string.IsNullOrWhiteSpace(terminalEntry?.Notes)
                        ? terminalEntry!.Notes!
                        : $"This order was {trackingInfo.CurrentStatus.ToLowerInvariant()} by the pharmacy.",
                    Timestamp = terminalTime,
                    IsCompleted = true,
                    IsCurrent = true,
                    IconClass = "bi-x-octagon-fill"
                });

                trackingInfo.EstimatedDelivery = $"Order {trackingInfo.CurrentStatus}";
            }
            else if (string.Equals(trackingInfo.CurrentStatus, "Delivered", StringComparison.OrdinalIgnoreCase)
                     && latestByStatus.TryGetValue("Delivered", out var deliveredEntry))
            {
                trackingInfo.EstimatedDelivery = $"Delivered on {deliveredEntry.ChangedAt.ToLocalTime():dd MMM yyyy, hh:mm tt}";
            }

            ViewBag.LastUpdatedDisplay = (histories.LastOrDefault()?.ChangedAt ?? trackingInfo.OrderDate)
                .ToLocalTime()
                .ToString("dd MMM yyyy, hh:mm:ss tt");

            return trackingInfo;
        }
    }
}

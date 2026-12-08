using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.DTOs.Safety;
using Roshetta.BLL.Services.Interfaces;
using Roshetta.BLL.Services.Safety;

namespace Roshetta.PL.Controllers
{
    // Module 1 (Roles, Access & Audit Log): real role check. A signed-in Customer is sent to /Account/AccessDenied.
    [Authorize(Roles = "Pharmacist,Admin")]
    public class SafetyFlagsController : StaffControllerBase
    {
        private readonly ISafetyFlagService _flags;

        public SafetyFlagsController(ISafetyFlagService flags, ICurrentUserService currentUser) : base(currentUser)
        {
            _flags = flags;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? status, string? severity)
        {
            return View(await _flags.GetIndexAsync(status, severity));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var flag = await _flags.GetDetailsAsync(id);
            if (flag == null) return NotFound();
            return View(flag);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Resolve(ResolveFlagInput input)
        {

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Choose how this flag was handled.";
                return RedirectToAction(nameof(Details), new { id = input.SafetyFlagId });
            }

            var result = await _flags.ResolveAsync(input.SafetyFlagId, input.Outcome, CurrentUserId);
            if (result.Success) TempData["SuccessMessage"] = $"Flag marked as {input.Outcome.ToLowerInvariant()}.";
            else TempData["ErrorMessage"] = result.Error;

            return RedirectToAction(nameof(Details), new { id = input.SafetyFlagId });
        }
    }
}

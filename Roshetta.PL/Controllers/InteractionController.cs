using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.DTOs.Safety;
using Roshetta.BLL.Services.Interfaces;
using Roshetta.BLL.Services.Safety;

namespace Roshetta.PL.Controllers
{
    public class InteractionController : SafetyControllerBase
    {
        private readonly IInteractionService _interactions;

        public InteractionController(IInteractionService interactions, ICurrentUserService currentUser) : base(currentUser)
        {
            _interactions = interactions;
        }

        [HttpGet]
        public async Task<IActionResult> Check()
        {

            return View(await _interactions.GetCheckPageAsync(CurrentUserId));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Check(InteractionCheckInput input)
        {

            input ??= new InteractionCheckInput();
            var run = await _interactions.RunCheckAsync(CurrentUserId, input.PlanItemIds ?? new List<int>(), input.MedicineIds ?? new List<int>());

            if (!run.Success)
            {
                var page = await _interactions.GetCheckPageAsync(CurrentUserId);
                page.Input = input;
                ModelState.AddModelError(string.Empty, run.Error ?? "The check could not be completed.");
                return View(page);
            }

            return RedirectToAction(nameof(Result), new { id = run.CheckId });
        }

        [HttpGet]
        public async Task<IActionResult> Result(int id)
        {

            var result = await _interactions.GetResultAsync(id, CurrentUserId, IsStaff);
            if (result == null) return NotFound();

            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> History()
        {

            return View(await _interactions.GetHistoryAsync(CurrentUserId));
        }
    }
}

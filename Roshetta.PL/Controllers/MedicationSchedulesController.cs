using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.Services.Medication;
using Roshetta.BLL.ViewModels.Medication;

namespace Roshetta.PL.Controllers
{
    public class MedicationSchedulesController : MedicationControllerBase
    {
        private readonly IMedicationScheduleService _schedules;
        public MedicationSchedulesController(IMedicationScheduleService schedules) => _schedules = schedules;

        [HttpGet]
        public async Task<IActionResult> Create(int planId)
        {
            var vm = await _schedules.NewAsync(CurrentUserId, planId);
            return vm == null ? NotFound() : View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ScheduleFormVm vm)
        {
            if (ModelState.IsValid)
            {
                var result = await _schedules.CreateAsync(CurrentUserId, vm);
                if (result.Succeeded) return RedirectToAction("Details", "MedicationPlans", new { id = vm.PlanId });
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not save the dose time.");
            }
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var vm = await _schedules.GetAsync(CurrentUserId, id);
            return vm == null ? NotFound() : View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ScheduleFormVm vm)
        {
            if (ModelState.IsValid)
            {
                var result = await _schedules.UpdateAsync(CurrentUserId, vm);
                if (result.Succeeded) return RedirectToAction("Details", "MedicationPlans", new { id = vm.PlanId });
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not save the dose time.");
            }
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var planId = await _schedules.DeleteAsync(CurrentUserId, id);
            return planId == null ? NotFound() : RedirectToAction("Details", "MedicationPlans", new { id = planId });
        }
    }
}

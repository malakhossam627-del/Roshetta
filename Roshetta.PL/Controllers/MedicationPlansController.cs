using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.Services.Medication;
using Roshetta.BLL.ViewModels.Medication;

namespace Roshetta.PL.Controllers
{
    public class MedicationPlansController : MedicationControllerBase
    {
        private readonly IMedicationPlanService _plans;
        public MedicationPlansController(IMedicationPlanService plans) => _plans = plans;

        public async Task<IActionResult> Index() => View(await _plans.GetAllAsync(CurrentUserId));

        public async Task<IActionResult> Details(int id)
        {
            var vm = await _plans.GetDetailsAsync(CurrentUserId, id);
            return vm == null ? NotFound() : View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Create() => View(await _plans.NewFormAsync());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PlanFormVm vm)
        {
            if (ModelState.IsValid)
            {
                var result = await _plans.CreateAsync(CurrentUserId, vm);
                if (result.Succeeded) return RedirectToAction(nameof(Index));
                ModelState.AddModelError(nameof(vm.MedicineName), result.Error ?? "Could not save the plan.");
            }
            vm.MedicineOptions = await _plans.GetMedicineOptionsAsync();
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var vm = await _plans.GetForEditAsync(CurrentUserId, id);
            return vm == null ? NotFound() : View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(PlanFormVm vm)
        {
            if (ModelState.IsValid)
            {
                var result = await _plans.UpdateAsync(CurrentUserId, vm);
                if (result.Succeeded) return RedirectToAction(nameof(Details), new { id = vm.Id });
                ModelState.AddModelError(nameof(vm.MedicineName), result.Error ?? "Could not save the plan.");
            }
            vm.MedicineOptions = await _plans.GetMedicineOptionsAsync();
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(int id)
        {
            await _plans.DeactivateAsync(CurrentUserId, id);
            return RedirectToAction(nameof(Index));
        }
    }
}

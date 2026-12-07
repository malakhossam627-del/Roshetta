using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.Services;
using Roshetta.BLL.ViewModels;
// using Microsoft.AspNetCore.Authorization;   // enable when Auth module is merged

namespace Roshetta.PL.Controllers
{
    // [Authorize(Roles = "Admin")]   // TODO: enable after Malak's Auth module is merged into main
    public class MedicineAdminController : Controller
    {
        private readonly IMedicineAdminService _service;

        public MedicineAdminController(IMedicineAdminService service)
        {
            _service = service;
        }

        public async Task<IActionResult> Index(string? term)
        {
            ViewBag.Term = term;
            var items = await _service.GetAllAsync(term);
            return View(items);
        }

        public async Task<IActionResult> Details(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new MedicineFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MedicineFormViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            await _service.CreateAsync(vm);
            TempData["Success"] = "Medicine created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var vm = await _service.GetForEditAsync(id);
            if (vm == null) return NotFound();
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, MedicineFormViewModel vm)
        {
            if (id != vm.MedicineId) return BadRequest();
            if (!ModelState.IsValid) return View(vm);

            var ok = await _service.UpdateAsync(vm);
            if (!ok) return NotFound();

            TempData["Success"] = "Medicine updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var (success, error) = await _service.DeleteAsync(id);

            if (!success)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = "Medicine deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}
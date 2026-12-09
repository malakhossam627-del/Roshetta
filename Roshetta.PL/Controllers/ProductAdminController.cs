using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.Services;
using Roshetta.BLL.ViewModels;
using Roshetta.PL.Services;
using Microsoft.AspNetCore.Authorization;

namespace Roshetta.PL.Controllers
{
    [Authorize(Roles = "Admin,Pharmacist")]
    public class ProductAdminController : Controller
    {
        private readonly IProductAdminService _service;
        private readonly IProductImageStorage _images;

        public ProductAdminController(IProductAdminService service, IProductImageStorage images)
        {
            _service = service;
            _images = images;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetActive(int id, bool active)
        {
            var existing = await _service.GetForEditAsync(id);
            if (existing == null) return NotFound();

            var (ok, error) = await _service.SetActiveAsync(id, active);
            if (ok) TempData["Success"] = active ? "Product activated." : "Product deactivated (hidden from the catalogue).";
            else TempData["Error"] = error;

            return RedirectToAction(nameof(Index), new { medicineId = existing.MedicineId });
        }

        public async Task<IActionResult> Index(int medicineId)
        {
            var vm = await _service.GetByMedicineAsync(medicineId);
            if (vm == null) return NotFound();
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int medicineId)
        {
            var vm = await _service.GetForCreateAsync(medicineId);
            if (vm == null) return NotFound();
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductFormViewModel vm, IFormFile? imageFile)
        {
            vm.ImageUrl = null;
            if (!ModelState.IsValid) return View(vm);

            var (url, uploadError) = await _images.SaveAsync(imageFile);
            if (uploadError != null)
            {
                ModelState.AddModelError("imageFile", uploadError);
                return View(vm);
            }

            vm.ImageUrl = url;
            var (ok, error) = await _service.CreateAsync(vm);
            if (!ok)
            {
                _images.DeleteIfUploaded(url);
                vm.ImageUrl = null;
                ModelState.AddModelError(nameof(vm.SKU), error ?? "Could not save the product.");
                return View(vm);
            }

            TempData["Success"] = "Product created successfully.";
            return RedirectToAction(nameof(Index), new { medicineId = vm.MedicineId });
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
        public async Task<IActionResult> Edit(int id, ProductFormViewModel vm, IFormFile? imageFile, bool removeImage)
        {
            var existing = await _service.GetForEditAsync(id);
            if (existing == null) return NotFound();

            vm.ProductId = id;
            vm.MedicineId = existing.MedicineId;
            vm.MedicineName = existing.MedicineName;
            vm.ImageUrl = existing.ImageUrl;

            if (!ModelState.IsValid) return View(vm);

            var (url, uploadError) = await _images.SaveAsync(imageFile);
            if (uploadError != null)
            {
                ModelState.AddModelError("imageFile", uploadError);
                return View(vm);
            }

            var newUrl = url ?? (removeImage ? null : existing.ImageUrl);
            vm.ImageUrl = newUrl;

            var (ok, error) = await _service.UpdateAsync(vm);
            if (!ok)
            {
                _images.DeleteIfUploaded(url);
                vm.ImageUrl = existing.ImageUrl;
                ModelState.AddModelError(nameof(vm.SKU), error ?? "Could not save the product.");
                return View(vm);
            }

            if (newUrl != existing.ImageUrl)
                _images.DeleteIfUploaded(existing.ImageUrl);

            TempData["Success"] = "Product updated successfully.";
            return RedirectToAction(nameof(Index), new { medicineId = existing.MedicineId });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var vm = await _service.GetForEditAsync(id);
            if (vm == null) return NotFound();
            return View(vm);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var existing = await _service.GetForEditAsync(id);
            if (existing == null) return NotFound();

            var (ok, error) = await _service.DeleteAsync(id);
            if (!ok)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Index), new { medicineId = existing.MedicineId });
            }

            _images.DeleteIfUploaded(existing.ImageUrl);
            TempData["Success"] = "Product deleted.";
            return RedirectToAction(nameof(Index), new { medicineId = existing.MedicineId });
        }
    }
}

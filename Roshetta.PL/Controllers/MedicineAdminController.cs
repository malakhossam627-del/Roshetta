using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.Services;
using Roshetta.BLL.ViewModels;
using Roshetta.PL.Services;

namespace Roshetta.PL.Controllers
{
    // Medicine management belongs to the staff screens: the Admin and Pharmacist sidebars both link here.
    [Authorize(Roles = "Admin,Pharmacist")]
    public class MedicineAdminController : Controller
    {
        private readonly IMedicineAdminService _service;
        private readonly IProductImageStorage _images;

        public MedicineAdminController(IMedicineAdminService service, IProductImageStorage images)
        {
            _service = service;
            _images = images;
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
            return View(new MedicineCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MedicineCreateViewModel vm, IFormFile? imageFile)
        {
            vm.ImageUrl = null;

            var wantsProduct =
                !string.IsNullOrWhiteSpace(vm.SKU) ||
                !string.IsNullOrWhiteSpace(vm.BrandNameEn) ||
                !string.IsNullOrWhiteSpace(vm.BrandNameAr) ||
                !string.IsNullOrWhiteSpace(vm.Strength) ||
                !string.IsNullOrWhiteSpace(vm.DosageForm) ||
                !string.IsNullOrWhiteSpace(vm.PackSize) ||
                vm.Price.HasValue || vm.StockQuantity.HasValue ||
                (imageFile != null && imageFile.Length > 0);

            if (wantsProduct && string.IsNullOrWhiteSpace(vm.SKU))
                ModelState.AddModelError(nameof(vm.SKU), "SKU is required to add the product and its image.");

            if (!ModelState.IsValid) return View(vm);

            string? uploadedUrl = null;
            if (wantsProduct)
            {
                var (url, uploadError) = await _images.SaveAsync(imageFile);
                if (uploadError != null)
                {
                    ModelState.AddModelError("imageFile", uploadError);
                    return View(vm);
                }
                uploadedUrl = url;
                vm.ImageUrl = url;
            }

            var (ok, error) = await _service.CreateWithProductAsync(vm);
            if (!ok)
            {
                _images.DeleteIfUploaded(uploadedUrl);
                vm.ImageUrl = null;
                ModelState.AddModelError(nameof(vm.SKU), error ?? "Could not save the medicine.");
                return View(vm);
            }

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
        public async Task<IActionResult> Edit(int id, MedicineFormViewModel vm, IFormFile? imageFile, bool removeImage)
        {
            if (id != vm.MedicineId) return BadRequest();

            var existing = await _service.GetForEditAsync(id);
            if (existing == null) return NotFound();

            // Server-owned fields: never trust the form
            vm.ProductCount = existing.ProductCount;
            vm.SingleProductId = existing.SingleProductId;
            vm.ImageUrl = existing.ImageUrl;

            if (!ModelState.IsValid) return View(vm);

            string? uploadedUrl = null;
            var newUrl = existing.ImageUrl;

            if (existing.SingleProductId.HasValue)
            {
                var (url, error) = await _images.SaveAsync(imageFile);
                if (error != null)
                {
                    ModelState.AddModelError("imageFile", error);
                    return View(vm);
                }

                uploadedUrl = url;
                newUrl = url ?? (removeImage ? null : existing.ImageUrl);
            }

            vm.ImageUrl = newUrl;

            var ok = await _service.UpdateAsync(vm);
            if (!ok)
            {
                _images.DeleteIfUploaded(uploadedUrl);
                return NotFound();
            }

            if (newUrl != existing.ImageUrl)
                _images.DeleteIfUploaded(existing.ImageUrl);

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

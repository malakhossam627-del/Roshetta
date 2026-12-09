using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.DTOs;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.PL.Controllers
{
    [Authorize]
    public class AddressController : Controller
    {
        private readonly IAddressService _addresses;

        public AddressController(IAddressService addresses) { _addresses = addresses; }

        private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET: /Address
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var list = await _addresses.GetAllAsync(UserId);
            return View(list);
        }

        // GET: /Address/Create
        [HttpGet]
        public IActionResult Create() => View(new AddressFormDto());

        // POST: /Address/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AddressFormDto dto)
        {
            if (!ModelState.IsValid) return View(dto);

            await _addresses.CreateAsync(UserId, dto);
            TempData["SuccessMessage"] = "Address added successfully.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Address/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var form = await _addresses.GetFormAsync(UserId, id);
            if (form == null) return NotFound();

            ViewBag.AddressId = id;
            return View(form);
        }

        // POST: /Address/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AddressFormDto dto)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.AddressId = id;
                return View(dto);
            }

            var ok = await _addresses.UpdateAsync(UserId, id, dto);
            if (!ok) return NotFound();

            TempData["SuccessMessage"] = "Address updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Address/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var ok = await _addresses.DeleteAsync(UserId, id);
            TempData[ok ? "SuccessMessage" : "ErrorMessage"] =
                ok ? "Address deleted." : "Address not found.";
            return RedirectToAction(nameof(Index));
        }
    }
}

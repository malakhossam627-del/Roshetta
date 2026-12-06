using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.DTOs;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.PL.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private static readonly string[] AllowedExt = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxImageSize = 2 * 1024 * 1024; // 2 MB

        private readonly IProfileService _profile;
        private readonly IWebHostEnvironment _env;

        public ProfileController(IProfileService profile, IWebHostEnvironment env)
        {
            _profile = profile;
            _env = env;
        }

        private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET: /Profile
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await _profile.GetAsync(UserId);
            if (model == null)
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return RedirectToAction("Login", "Account");
            }
            ViewBag.ImageUrl = GetImageUrl(model.Id);
            return View(model);
        }

        // GET: /Profile/Edit
        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var p = await _profile.GetAsync(UserId);
            if (p == null) return RedirectToAction("Login", "Account");

            ViewBag.Email = p.Email;
            ViewBag.ImageUrl = GetImageUrl(p.Id);
            return View(new EditProfileDto { FullName = p.FullName, Phone = p.Phone });
        }

        // POST: /Profile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditProfileDto dto, IFormFile? image)
        {
            var id = UserId;

            if (image != null && image.Length > 0)
            {
                var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
                if (!AllowedExt.Contains(ext))
                    ModelState.AddModelError("", "Image must be JPG, PNG or WEBP.");
                else if (image.Length > MaxImageSize)
                    ModelState.AddModelError("", "Image must be 2 MB or smaller.");
            }

            if (!ModelState.IsValid)
            {
                var p = await _profile.GetAsync(id);
                ViewBag.Email = p?.Email;
                ViewBag.ImageUrl = GetImageUrl(id);
                return View(dto);
            }

            var ok = await _profile.UpdateAsync(id, dto);
            if (!ok) return RedirectToAction("Login", "Account");

            if (image != null && image.Length > 0)
                await SaveImageAsync(id, image);
            TempData["SuccessMessage"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- helpers ----------
        private string UploadsDir => Path.Combine(_env.WebRootPath, "uploads", "profiles");

        private string? GetImageUrl(int id)
        {
            if (!Directory.Exists(UploadsDir)) return null;
            var file = Directory.GetFiles(UploadsDir, $"{id}.*").FirstOrDefault();
            return file == null ? null : $"/uploads/profiles/{Path.GetFileName(file)}?v={System.IO.File.GetLastWriteTimeUtc(file).Ticks}";
        }

        private async Task SaveImageAsync(int id, IFormFile image)
        {
            Directory.CreateDirectory(UploadsDir);
            foreach (var old in Directory.GetFiles(UploadsDir, $"{id}.*"))
                System.IO.File.Delete(old);

            var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
            var path = Path.Combine(UploadsDir, $"{id}{ext}");
            using var fs = new FileStream(path, FileMode.Create);
            await image.CopyToAsync(fs);
        }
    }
}
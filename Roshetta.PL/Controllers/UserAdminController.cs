using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.DTOs.Access;
using Roshetta.BLL.Services.Access;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.PL.Controllers
{
    /// <summary>Admin-only user administration: who has which role, and how to switch an account off.</summary>
    [Authorize(Roles = AccessRoles.Admin)]
    public class UserAdminController : Controller
    {
        private readonly IUserAdminService _users;
        private readonly ICurrentUserService _currentUser;

        public UserAdminController(IUserAdminService users, ICurrentUserService currentUser)
        {
            _users = users;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? role)
        {
            return View(await _users.GetIndexAsync(search, role));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(ChangeRoleInput input)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Choose a role first.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _users.ChangeRoleAsync(input.UserId, input.Role, _currentUser.GetCurrentUserId());
            if (result.Success) TempData["SuccessMessage"] = result.Message;
            else TempData["ErrorMessage"] = result.Error;

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(int userId)
        {
            var result = await _users.DeactivateAsync(userId, _currentUser.GetCurrentUserId());
            if (result.Success) TempData["SuccessMessage"] = result.Message;
            else TempData["ErrorMessage"] = result.Error;

            return RedirectToAction(nameof(Index));
        }
    }
}

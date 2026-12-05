using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.PL.Controllers
{
    [Authorize]
    public class ConsentController : Controller
    {
        private readonly IConsentService _consents;

        public ConsentController(IConsentService consents) { _consents = consents; }

        private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // GET: /Consent
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var items = await _consents.GetAllAsync(UserId);
            return View(items);
        }

        // POST: /Consent/Grant
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Grant(string purpose)
        {
            var ok = await _consents.GrantAsync(UserId, purpose);
            TempData[ok ? "SuccessMessage" : "ErrorMessage"] =
                ok ? "Consent granted." : "Unknown consent type.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Consent/Withdraw
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Withdraw(string purpose)
        {
            var ok = await _consents.WithdrawAsync(UserId, purpose);
            TempData[ok ? "SuccessMessage" : "ErrorMessage"] =
                ok ? "Consent withdrawn." : "Nothing to withdraw.";
            return RedirectToAction(nameof(Index));
        }
    }
}
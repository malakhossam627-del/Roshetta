using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data.Contexts;
using Roshetta.BLL.Services;
using Roshetta.BLL.Services.Interfaces;
using Roshetta.BLL.Services.Medication;
using Roshetta.PL.Models;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace Roshetta.PL.Controllers
{
    public class HomeController : Controller
    {
        private readonly RoshettaDbContext _context;
        private readonly ICartService _cartService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IPharmacyScopeService _pharmacyScopeService;
        private readonly IDoseEventService _doseEvents;

        public HomeController(
            RoshettaDbContext context,
            ICartService cartService,
            ICurrentUserService currentUserService,
            IPharmacyScopeService pharmacyScopeService,
            IDoseEventService doseEvents)
        {
            _context = context;
            _cartService = cartService;
            _currentUserService = currentUserService;
            _pharmacyScopeService = pharmacyScopeService;
            _doseEvents = doseEvents;
        }

        // Dashboard View (Wireframe - 3)
        // Public landing page for visitors; the dashboard for signed-in users.
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            if (User.Identity?.IsAuthenticated != true)
                return View("Landing");

            // Staff accounts work in their own area, the same place login sends them.
            if (User.IsInRole("Admin")) return RedirectToAction("Index", "UserAdmin");

            // A pharmacist only goes to the pharmacy dashboard when that dashboard has a pharmacy to
            // render. Without one it redirects back here, so the two screens would bounce forever;
            // in that case fall through to the normal dashboard below.
            if (User.IsInRole("Pharmacist") &&
                await _pharmacyScopeService.GetPharmacyIdAsync(_currentUserService.GetCurrentUserId()) != null)
            {
                return RedirectToAction("Index", "PharmacyDashboard");
            }

            var userId = _currentUserService.GetCurrentUserId();
            var orders = await _context.CustomerOrders
                .Where(o => o.CustomerUserId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .Take(5)
                .ToListAsync();

            var medicines = await _context.Inventories
                .Include(i => i.Product)
                    .ThenInclude(p => p.Medicine)
                .Where(i => i.Product.IsActive)
                .Take(4)
                .ToListAsync();

            ViewBag.TotalOrdersCount = await _context.CustomerOrders.CountAsync(o => o.CustomerUserId == userId);
            ViewBag.ActiveOrdersCount = await _context.CustomerOrders.CountAsync(o => o.CustomerUserId == userId && o.Status != "Delivered" && o.Status != "Cancelled");
            ViewBag.MedicinesCount = await _context.Inventories.CountAsync();
            ViewBag.UserName = _currentUserService.GetCurrentUserName();

            // The dashboard shows this account's own numbers, never a stand-in set.
            ViewBag.ActivePlansCount = await _context.MedicationPlans
                .CountAsync(p => p.UserId == userId && p.Status == "Active");

            var today = await _doseEvents.GetDayAsync(userId, null);
            ViewBag.TodayDoses = today.Events;

            // Adherence: of the doses that came due in the last 30 days, how many were marked taken.
            var nowUtc = DateTime.UtcNow;
            var sinceUtc = nowUtc.AddDays(-30);
            var dueStatuses = await _context.DoseEvents.AsNoTracking()
                .Where(e => e.Schedule.IsActive && e.Schedule.PlanItem.Plan.UserId == userId
                            && e.ScheduledAtUtc >= sinceUtc && e.ScheduledAtUtc <= nowUtc)
                .Select(e => e.Status)
                .ToListAsync();
            ViewBag.AdherenceRate = dueStatuses.Count == 0
                ? (int?)null
                : (int)Math.Round(100.0 * dueStatuses.Count(s => s == "Taken") / dueStatuses.Count);

            return View(medicines);
        }

        // Words used to sort medicines into the category pills. The database has no category column,
        // so this works on names and intended use and needs no schema change.
        private static readonly Dictionary<string, string[]> CategoryKeywords = new()
        {
            ["Pain Relief"]  = new[] { "panadol", "paracetamol", "brufen", "ibuprofen", "cataflam", "diclofenac", "pain", "fever" },
            ["Antibiotics"]  = new[] { "augmentin", "amoxicillin", "antibiotic", "infection", "bacteria" },
            ["Heart Health"] = new[] { "concor", "bisoprolol", "heart", "blood pressure", "cardio" },
            ["Digestive"]    = new[] { "antinal", "nifuroxazide", "diarrhea", "diarrhoea", "stomach", "digest", "acid", "ulcer" },
            ["Supplements"]  = new[] { "limitless", "omega", "retard", "vitamin", "supplement", "devarol" }
        };

        // Pharmacy Catalog View (Wireframe - 4)
        public async Task<IActionResult> Pharmacy(string? category = "All", string? search = null)
        {
            var all = await _context.Inventories
                .AsNoTracking()
                .Include(i => i.Product)
                    .ThenInclude(p => p.Medicine)
                .Where(i => i.Product.IsActive)
                .ToListAsync();

            static string Text(Rosetta.DAL.Entites.Pharmacy.Inventory i) => MedicineSearch.Haystack(
                i.Product.BrandNameEn, i.Product.BrandNameAr,
                i.Product.Medicine.NameEn, i.Product.Medicine.NameAr, i.Product.Medicine.IntendedUse,
                i.Product.Strength, i.Product.DosageForm, i.Product.PackSize);

            // Folded once per medicine, so the category pills and the search box compare the same text.
            var folded = all.ToDictionary(i => i.InventoryId, i => MedicineSearch.Normalize(Text(i)));

            IEnumerable<Rosetta.DAL.Entites.Pharmacy.Inventory> items = all;

            if (!string.IsNullOrEmpty(category) && CategoryKeywords.TryGetValue(category, out var words))
            {
                var normalizedWords = words.Select(MedicineSearch.Normalize).ToArray();
                items = items.Where(i => normalizedWords.Any(w => folded[i.InventoryId].Contains(w, StringComparison.Ordinal)));
            }

            // Every word of the search has to appear in the medicine, in English or in Arabic.
            var tokens = MedicineSearch.Tokenize(search);
            if (tokens.Length > 0)
                items = items.Where(i => MedicineSearch.Matches(Text(i), tokens));

            ViewBag.ActiveCategory = category ?? "All";
            ViewBag.Search = search?.Trim();
            return View(items.ToList());
        }

        // My Medication Plan. The real screen (with the account's own doses) lives in the medication
        // module, so this address forwards there instead of showing a mockup.
        public IActionResult Medications() => RedirectToAction("Today", "DoseEvents");

        // Public landing page (new design). It needs no data, so anyone can open it.
        [AllowAnonymous]
        public IActionResult Landing()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}

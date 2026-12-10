using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data.Contexts;
using Roshetta.BLL.Services;
using Roshetta.BLL.Services.Interfaces;
using Roshetta.PL.Models;

namespace Roshetta.PL.Controllers
{
    // The search box in the header searches the whole site: medicines, the account's own medication
    // plans and the account's own orders. The box on the catalogue page stays inside the catalogue,
    // so the two boxes do different jobs instead of both landing on the same medicine results.
    public class SearchController : Controller
    {
        // How many medicines the results page shows before sending the visitor to the catalogue.
        private const int MedicinePreviewCount = 8;

        private readonly RoshettaDbContext _context;
        private readonly ICatalogService _catalogService;
        private readonly ICurrentUserService _currentUserService;

        public SearchController(
            RoshettaDbContext context,
            ICatalogService catalogService,
            ICurrentUserService currentUserService)
        {
            _context = context;
            _catalogService = catalogService;
            _currentUserService = currentUserService;
        }

        // Anyone may search the medicines, so this page is open. The plans and orders sections hold the
        // signed-in account's own data and stay empty for a visitor.
        [AllowAnonymous]
        public async Task<IActionResult> Index(string? term)
        {
            var model = new SearchResultsViewModel { Term = term?.Trim() ?? string.Empty };

            // Nothing typed yet: the page asks for a term instead of listing everything.
            var tokens = MedicineSearch.Tokenize(model.Term);
            if (tokens.Length == 0) return View(model);

            var medicines = await _catalogService.SearchAsync(model.Term);
            model.MedicineTotalCount = medicines.Count;
            model.Medicines = medicines.Take(MedicinePreviewCount).ToList();

            if (User.Identity?.IsAuthenticated != true) return View(model);

            model.IsSignedIn = true;
            var userId = _currentUserService.GetCurrentUserId();

            // The account's plans and orders are small sets, so they are loaded and matched in memory.
            // A plan name is free text and has to be compared the same way the catalogue compares
            // medicine names (Arabic spellings, Arabic-Indic digits), which the database cannot do here.
            var plans = await _context.MedicationPlans
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            model.Plans = plans
                .Where(p => MedicineSearch.Matches(p.PlanName, tokens))
                .Select(p => new PlanSearchResult
                {
                    PlanId = p.PlanId,
                    PlanName = p.PlanName,
                    Status = p.Status,
                    StartDate = p.StartDate,
                    EndDate = p.EndDate
                })
                .ToList();

            var orders = await _context.CustomerOrders
                .AsNoTracking()
                .Where(o => o.CustomerUserId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            model.Orders = orders
                .Where(o => MedicineSearch.Matches(o.OrderNumber, tokens))
                .Select(o => new OrderSearchResult
                {
                    OrderId = o.OrderId,
                    OrderNumber = o.OrderNumber,
                    Status = o.Status,
                    TotalAmount = o.TotalAmount,
                    CreatedAt = o.CreatedAt
                })
                .ToList();

            return View(model);
        }
    }
}

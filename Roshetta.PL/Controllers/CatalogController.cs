using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data.Contexts;
using Roshetta.BLL.Services;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.PL.Controllers
{
    [Route("pharmacy")]
    public class CatalogController : Controller
    {
        private readonly ICatalogService _catalogService;
        private readonly ICartService _cartService;
        private readonly ICurrentUserService _currentUserService;
        private readonly RoshettaDbContext _context;

        public CatalogController(
            ICatalogService catalogService,
            ICartService cartService,
            ICurrentUserService currentUserService,
            RoshettaDbContext context)
        {
            _catalogService = catalogService;
            _cartService = cartService;
            _currentUserService = currentUserService;
            _context = context;
        }

        [HttpGet("", Order = -1)]
        [HttpGet("Index", Order = 1)]
        public async Task<IActionResult> Index()
        {
            var items = await _catalogService.GetAllAsync();
            return View(items);
        }

        [HttpGet("Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var item = await _catalogService.GetDetailsAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpGet("Search")]
        public async Task<IActionResult> Search(string term)
        {
            var items = await _catalogService.SearchAsync(term);
            ViewBag.Term = term;
            return View(items);
        }

        // Redirect legacy /catalogue and /catalog routes to /pharmacy
        [HttpGet("/catalogue")]
        [HttpGet("/catalogue/Index")]
        [HttpGet("/catalog")]
        [HttpGet("/catalog/Index")]
        public IActionResult RedirectToPharmacy() => Redirect("/pharmacy");

        [HttpGet("/catalogue/Details/{id:int}")]
        [HttpGet("/catalog/Details/{id:int}")]
        public IActionResult RedirectDetailsToPharmacy(int id) => Redirect($"/pharmacy/Details/{id}");

        [HttpGet("/catalogue/Search")]
        [HttpGet("/catalog/Search")]
        public IActionResult RedirectSearchToPharmacy(string? term)
            => string.IsNullOrEmpty(term)
                ? Redirect("/pharmacy/Search")
                : Redirect($"/pharmacy/Search?term={Uri.EscapeDataString(term)}");

        // The catalogue lists products, while the cart works with the stock row of a pharmacy, so
        // this picks the cheapest stock row that actually has the product and adds that to the cart.
        [HttpPost("AddToCart")]
        [HttpPost("/Catalog/AddToCart")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(int productId, int quantity = 1, string? returnUrl = null)
        {
            var userId = _currentUserService.GetCurrentUserId();

            var inventoryId = await _context.Inventories
                .Where(i => i.ProductId == productId && i.StockQuantity > 0 && i.Product.IsActive)
                .OrderBy(i => i.UnitPrice)
                .Select(i => (int?)i.InventoryId)
                .FirstOrDefaultAsync();

            if (inventoryId == null)
            {
                TempData["ErrorMessage"] = "This medicine is out of stock right now.";
            }
            else
            {
                var result = await _cartService.AddToCartAsync(userId, inventoryId.Value, Math.Max(1, quantity));
                if (result.Success) TempData["SuccessMessage"] = result.Message;
                else TempData["ErrorMessage"] = result.Message;
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(nameof(Index));
        }
    }
}

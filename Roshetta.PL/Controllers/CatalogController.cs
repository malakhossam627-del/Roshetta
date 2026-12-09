using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.Services;

namespace Roshetta.PL.Controllers
{
    public class CatalogController : Controller
    {
        private readonly ICatalogService _catalogService;

        public CatalogController(ICatalogService catalogService)
        {
            _catalogService = catalogService;
        }

        public async Task<IActionResult> Index()
        {
            var items = await _catalogService.GetAllAsync();
            return View(items);
        }

        public async Task<IActionResult> Details(int id)
        {
            var item = await _catalogService.GetDetailsAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        public async Task<IActionResult> Search(string term)
        {
            var items = await _catalogService.SearchAsync(term);
            ViewBag.Term = term;
            return View(items);
        }
    }
}
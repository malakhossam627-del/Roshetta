using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.DTOs.Safety;
using Roshetta.BLL.Services.Interfaces;
using Roshetta.BLL.Services.Safety;

namespace Roshetta.PL.Controllers
{
    // Module 1 (Roles, Access & Audit Log): real role check. A signed-in Customer is sent to /Account/AccessDenied.
    [Authorize(Roles = "Pharmacist,Admin")]
    public class KnowledgeBaseController : StaffControllerBase
    {
        private readonly IKnowledgeBaseService _knowledgeBase;

        public KnowledgeBaseController(IKnowledgeBaseService knowledgeBase, ICurrentUserService currentUser) : base(currentUser)
        {
            _knowledgeBase = knowledgeBase;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? status)
        {
            ViewBag.Search = search;
            ViewBag.Status = status ?? "All";
            return View(await _knowledgeBase.ListAsync(search, status));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var doc = await _knowledgeBase.GetAsync(id);
            if (doc == null) return NotFound();
            return View(doc);
        }

        [HttpGet]
        public IActionResult Create() => View(new KbDocumentInput());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(KbDocumentInput input)
        {
            if (!ModelState.IsValid) return View(input);

            var result = await _knowledgeBase.CreateAsync(input, CurrentUserId);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not create the document.");
                return View(input);
            }

            TempData["SuccessMessage"] = "Document saved as a draft. Review it, then publish it so the assistant can use it.";
            return RedirectToAction(nameof(Details), new { id = result.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var input = await _knowledgeBase.GetForEditAsync(id);
            if (input == null) return NotFound();

            ViewBag.DocumentId = id;
            return View(input);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, KbDocumentInput input)
        {

            ViewBag.DocumentId = id;
            if (!ModelState.IsValid) return View(input);

            var result = await _knowledgeBase.UpdateAsync(id, input, CurrentUserId);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not update the document.");
                return View(input);
            }

            TempData["SuccessMessage"] = "Changes saved. The document is a draft again and needs to be published.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Publish(int id)
        {

            var result = await _knowledgeBase.PublishAsync(id, CurrentUserId);
            if (result.Success) TempData["SuccessMessage"] = "Document published. The assistant can now cite it.";
            else TempData["ErrorMessage"] = result.Error;

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}

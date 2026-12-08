using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Roshetta.BLL.DTOs.Access;
using Roshetta.BLL.Services.Access;

namespace Roshetta.PL.Controllers
{
    /// <summary>Admin-only audit trail: every role change, deactivation and staff action already written by the services.</summary>
    [Authorize(Roles = AccessRoles.Admin)]
    public class AuditLogController : Controller
    {
        private readonly IAuditLogService _audit;

        public AuditLogController(IAuditLogService audit)
        {
            _audit = audit;
        }

        // "action" is a route value in the default route, so the filter parameter is called actionName:
        // a parameter named action binds to the current action name ("Index") and filters everything out.
        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? actionName, DateTime? from, DateTime? to)
        {
            return View(await _audit.GetIndexAsync(search, actionName, from, to));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var entry = await _audit.GetDetailsAsync(id);
            if (entry == null) return NotFound();
            return View(entry);
        }
    }
}

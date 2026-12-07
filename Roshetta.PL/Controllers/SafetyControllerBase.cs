using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Roshetta.BLL.Services.Interfaces;
using Roshetta.PL.Services;

namespace Roshetta.PL.Controllers
{
    /// <summary>Shared helpers for the four Module 6 controllers.</summary>
    public abstract class SafetyControllerBase : Controller
    {
        private readonly ICurrentUserService _currentUser;

        protected SafetyControllerBase(ICurrentUserService currentUser)
        {
            _currentUser = currentUser;
        }

        // Same service the cart/orders modules use (login claim, or demo user 1 when nobody is signed in).
        protected int CurrentUserId => _currentUser.GetCurrentUserId();

        protected bool IsStaff =>
            SafetyAccess.IsStaff(User, HttpContext.RequestServices.GetRequiredService<IHostEnvironment>());

        protected bool IsAjax =>
            string.Equals(Request.Headers["X-Requested-With"].ToString(), "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

        protected string? FirstModelError() =>
            ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));
    }

    /// <summary>Base for pharmacist/admin-only screens (knowledge base editing, safety flag review).</summary>
    public abstract class StaffControllerBase : SafetyControllerBase
    {
        protected StaffControllerBase(ICurrentUserService currentUser) : base(currentUser)
        {
        }

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (!IsStaff)
            {
                TempData["ErrorMessage"] = "This area is for pharmacists and administrators only.";
                context.Result = RedirectToAction("Index", "Home");
                return;
            }

            await next();
        }
    }
}

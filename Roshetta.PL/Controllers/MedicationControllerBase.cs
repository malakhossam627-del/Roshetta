using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Roshetta.PL.Controllers
{
    // Every medication screen belongs to the signed-in user: an anonymous visitor goes to the login page.
    [Authorize]
    public abstract class MedicationControllerBase : Controller
    {
        // Id of the logged-in user (Malak's login stores it in the NameIdentifier claim).
        // [Authorize] guarantees the claim exists; there is deliberately no anonymous fallback.
        protected int CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    }
}

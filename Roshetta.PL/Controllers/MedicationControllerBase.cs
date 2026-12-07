using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Roshetta.PL.Controllers
{
    public abstract class MedicationControllerBase : Controller
    {
        // Id of the logged-in user (Malak's login stores it in the NameIdentifier claim).
        // TODO(auth): remove the fallback to user 1 once the login module is merged.
        protected int CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 1;
    }
}

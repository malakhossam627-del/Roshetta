using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data.Contexts;

namespace Roshetta.PL.Services
{
    /// <summary>
    /// Runs on every request that carries a sign-in cookie. It is what makes UserAdmin → Deactivate real:
    /// the login form already refuses an inactive account, but without this a deactivated person keeps browsing
    /// on the cookie they already have until it expires (14 days).
    /// Cost: one small indexed read per request, which the in-memory demo database handles trivially.
    /// </summary>
    public class ActiveUserCookieEvents : CookieAuthenticationEvents
    {
        public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
        {
            var idClaim = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(idClaim, out var userId)) return;

            var db = context.HttpContext.RequestServices.GetRequiredService<RoshettaDbContext>();
            var isActive = await db.AppUsers.AsNoTracking()
                .AnyAsync(u => u.UserId == userId && u.IsActive);

            if (isActive) return;

            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}

using System.Security.Claims;

namespace Roshetta.PL.Services
{
    /// <summary>Who may use the pharmacist/admin screens of Module 6 (knowledge base, safety flags).</summary>
    public static class SafetyAccess
    {
        public static bool IsStaff(ClaimsPrincipal? user, IHostEnvironment env)
        {
            if (user?.Identity?.IsAuthenticated == true)
            {
                return user.IsInRole("Pharmacist") || user.IsInRole("Admin");
            }

            // TODO: when every page requires login, remove this. Until then the team demo
            // (no login, Development only) can open the staff screens like the other modules' staff pages.
            return env.IsDevelopment();
        }
    }
}

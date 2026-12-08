using System.Security.Claims;

namespace Roshetta.PL.Services
{
    /// <summary>
    /// Who may use the pharmacist/admin screens (knowledge base, safety flags). The roles come from the role
    /// claims written into the auth cookie at sign-in, so a role change applies the next time that person signs in.
    /// There is no anonymous fallback: Module 1 (Roles, Access &amp; Audit Log) replaced the old Development one.
    /// </summary>
    public static class SafetyAccess
    {
        public static bool IsStaff(ClaimsPrincipal? user)
        {
            if (user?.Identity?.IsAuthenticated != true) return false;

            return user.IsInRole("Pharmacist") || user.IsInRole("Admin");
        }
    }
}

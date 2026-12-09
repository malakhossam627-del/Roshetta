using Microsoft.AspNetCore.Http;
using Roshetta.BLL.Services.Interfaces;
using System.Security.Claims;

namespace Roshetta.PL.Services
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public int GetCurrentUserId()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated == true)
            {
                var idClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(idClaim, out var id))
                {
                    return id;
                }
            }

            // Nobody is signed in. Every page except the landing/login/register pages requires a
            // signed-in user, so no data is ever loaded for this id (0 matches no account).
            return 0;
        }

        public string GetCurrentUserName()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated == true && !string.IsNullOrEmpty(user.Identity.Name))
            {
                return user.Identity.Name;
            }

            return "Guest";
        }
    }
}

using Roshetta.BLL.DTOs;

namespace Roshetta.BLL.Services.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResult> RegisterAsync(RegisterDto dto);
        Task<AuthResult> LoginAsync(LoginDto dto);
        Task<AuthResult> ChangePasswordAsync(int userId, ChangePasswordDto dto);
    }
}
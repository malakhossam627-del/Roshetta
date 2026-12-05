using Roshetta.BLL.DTOs;

namespace Roshetta.BLL.Services.Interfaces
{
    public interface IConsentService
    {
        Task<List<ConsentItemDto>> GetAllAsync(int userId);
        Task<bool> GrantAsync(int userId, string purpose);
        Task<bool> WithdrawAsync(int userId, string purpose);
    }
}
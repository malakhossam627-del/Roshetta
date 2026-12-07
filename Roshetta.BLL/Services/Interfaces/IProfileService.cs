using Roshetta.BLL.DTOs;

namespace Roshetta.BLL.Services.Interfaces
{
    public interface IProfileService
    {
        Task<ProfileDto?> GetAsync(int userId);
        Task<bool> UpdateAsync(int userId, EditProfileDto dto);
    }
}
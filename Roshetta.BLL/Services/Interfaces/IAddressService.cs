using Roshetta.BLL.DTOs;

namespace Roshetta.BLL.Services.Interfaces
{
    public interface IAddressService
    {
        Task<List<AddressDto>> GetAllAsync(int userId);
        Task<AddressFormDto?> GetFormAsync(int userId, int addressId);
        Task CreateAsync(int userId, AddressFormDto dto);
        Task<bool> UpdateAsync(int userId, int addressId, AddressFormDto dto);
        Task<bool> DeleteAsync(int userId, int addressId);
    }
}
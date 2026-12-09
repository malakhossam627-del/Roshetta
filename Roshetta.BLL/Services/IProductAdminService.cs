using Roshetta.BLL.ViewModels;

namespace Roshetta.BLL.Services
{
    public interface IProductAdminService
    {
        Task<(bool Success, string? Error)> SetActiveAsync(int productId, bool active);
        Task<ProductAdminListViewModel?> GetByMedicineAsync(int medicineId);
        Task<ProductFormViewModel?> GetForCreateAsync(int medicineId);
        Task<ProductFormViewModel?> GetForEditAsync(int productId);
        Task<(bool Success, string? Error)> CreateAsync(ProductFormViewModel vm);
        Task<(bool Success, string? Error)> UpdateAsync(ProductFormViewModel vm);
        Task<(bool Success, string? Error)> DeleteAsync(int productId);
    }
}

using Roshetta.BLL.ViewModels;

namespace Roshetta.BLL.Services
{
    public interface IProductAdminService
    {
        Task<ProductAdminListViewModel?> GetByMedicineAsync(int medicineId);
        Task<ProductFormViewModel?> GetForCreateAsync(int medicineId);
        Task<ProductFormViewModel?> GetForEditAsync(int productId);
        Task<(bool Success, string? Error)> CreateAsync(ProductFormViewModel vm);
        Task<(bool Success, string? Error)> UpdateAsync(ProductFormViewModel vm);
        Task<(bool Success, string? Error)> DeleteAsync(int productId);
    }
}
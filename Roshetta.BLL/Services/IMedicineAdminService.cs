using Roshetta.BLL.ViewModels;

namespace Roshetta.BLL.Services
{
    public interface IMedicineAdminService
    {
        Task<List<MedicineAdminListItemViewModel>> GetAllAsync(string? term);
        Task<MedicineAdminDetailsViewModel?> GetByIdAsync(int id);
        Task<MedicineFormViewModel?> GetForEditAsync(int id);
        Task<int> CreateAsync(MedicineFormViewModel vm);
        Task<(bool Success, string? Error)> CreateWithProductAsync(MedicineCreateViewModel vm);
        Task<(bool Success, bool ResetToDraft)> UpdateAsync(MedicineFormViewModel vm);
        Task<(bool Success, string? Error)> SubmitForReviewAsync(int id);
        Task<(bool Success, string? Error)> SetActiveAsync(int id, bool active);
        Task<(bool Success, string? Error)> DeleteAsync(int id);
    }
}
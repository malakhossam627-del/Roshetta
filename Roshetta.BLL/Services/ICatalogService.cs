using Roshetta.BLL.ViewModels;

namespace Roshetta.BLL.Services
{
    public interface ICatalogService
    {
        Task<List<CatalogItemViewModel>> GetAllAsync();
        Task<CatalogItemViewModel?> GetByIdAsync(int productId);
        Task<List<CatalogItemViewModel>> SearchAsync(string term);
        Task<CatalogDetailsViewModel?> GetDetailsAsync(int productId);
    }
    
}
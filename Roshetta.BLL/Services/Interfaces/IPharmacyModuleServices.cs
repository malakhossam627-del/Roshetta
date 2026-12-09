using Roshetta.BLL.DTOs;

namespace Roshetta.BLL.Services.Interfaces
{
    /// <summary>Resolves which pharmacy the signed-in pharmacist works for.</summary>
    public interface IPharmacyScopeService
    {
        Task<int?> GetPharmacyIdAsync(int userId);
    }

    public interface IPharmacyDashboardService
    {
        Task<PharmacyDashboardDto?> GetDashboardAsync(int userId);
    }

    public interface IInventoryService
    {
        Task<InventoryListDto> GetInventoryAsync(int userId, string? search, string? filter);
        Task<InventoryListDto> GetLowStockAsync(int userId);
        Task<InventoryItemDto?> GetItemAsync(int userId, int inventoryId);
        Task<(bool Success, string Message)> UpdateStockAsync(int userId, UpdateStockDto dto);
        Task<(bool Success, string Message)> UpdatePriceAsync(int userId, UpdatePriceDto dto);
    }

    public interface IPharmacistOrderService
    {
        Task<List<PharmacistOrderSummaryDto>> GetOrdersAsync(int userId, string? filter, string? search);
        Task<PharmacistOrderDetailsDto?> GetDetailsAsync(int userId, int orderId);
        Task<(bool Success, string Message)> ApproveAsync(int userId, int orderId);
        Task<(bool Success, string Message)> RejectAsync(int userId, int orderId, string reason);
        Task<(bool Success, string Message)> UpdateStatusAsync(int userId, int orderId, string newStatus, string? notes);
    }

    public interface IMedicineReviewService
    {
        Task<List<MedicineReviewItemDto>> GetQueueAsync(string? status);
        Task<MedicineReviewDetailsDto?> GetDetailsAsync(int medicineId);
        Task<(bool Success, string Message)> ApproveAsync(int userId, int medicineId);
        Task<(bool Success, string Message)> RejectAsync(int userId, int medicineId, string? reason);
    }
}

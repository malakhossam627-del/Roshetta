using System.ComponentModel.DataAnnotations;

namespace Roshetta.BLL.DTOs
{
    // ============ Dashboard ============
    public class PharmacyDashboardDto
    {
        public string PharmacyName { get; set; } = string.Empty;
        public int OrdersToday { get; set; }
        public int PendingRxReviews { get; set; }
        public int ActiveOrders { get; set; }
        public int LowStockCount { get; set; }
        public int OutOfStockCount { get; set; }
        public int PendingMedicineReviews { get; set; }
        // Safety flags are raised per customer, not per pharmacy, so this counts every open flag.
        public int OpenSafetyFlags { get; set; }
        public decimal RevenueToday { get; set; }
        public List<PharmacistOrderSummaryDto> RecentOrders { get; set; } = new();
        public List<InventoryItemDto> LowStockItems { get; set; } = new();
    }

    // ============ Inventory ============
    public class InventoryItemDto
    {
        public int InventoryId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductNameAr { get; set; }
        public string? Strength { get; set; }
        public string? DosageForm { get; set; }
        public string? PackSize { get; set; }
        public string? SKU { get; set; }
        public string? PrescriptionType { get; set; }
        public int StockQuantity { get; set; }
        public decimal UnitPrice { get; set; }
        public DateTime UpdatedAt { get; set; }

        public bool IsRx => string.Equals(PrescriptionType, "Rx", StringComparison.OrdinalIgnoreCase);
        // "Out", "Low" or "In" - used for badges
        public string StockLevel => StockQuantity <= 0 ? "Out" : StockQuantity <= 20 ? "Low" : "In";
    }

    public class InventoryListDto
    {
        public List<InventoryItemDto> Items { get; set; } = new();
        public string? Search { get; set; }
        public string Filter { get; set; } = "All";
        public int TotalCount { get; set; }
        public int LowCount { get; set; }
        public int OutCount { get; set; }
    }

    public class UpdateStockDto
    {
        public int InventoryId { get; set; }

        [Required(ErrorMessage = "Stock quantity is required.")]
        [Range(0, 100000, ErrorMessage = "Stock must be between 0 and 100,000.")]
        public int StockQuantity { get; set; }
    }

    public class UpdatePriceDto
    {
        public int InventoryId { get; set; }

        [Required(ErrorMessage = "Price is required.")]
        [Range(0.01, 100000, ErrorMessage = "Price must be between 0.01 and 100,000 EGP.")]
        public decimal UnitPrice { get; set; }
    }

    // ============ Pharmacist Orders ============
    public class PharmacistOrderSummaryDto
    {
        public int OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? RxReviewStatus { get; set; }
        public decimal TotalAmount { get; set; }
        public int ItemCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool RequiresRxReview => string.Equals(Status, "Pharmacist Review", StringComparison.OrdinalIgnoreCase);
    }

    public class PharmacistOrderItemDto
    {
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
        public bool IsRx { get; set; }
    }

    public class OrderHistoryEntryDto
    {
        public string Status { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string ChangedBy { get; set; } = string.Empty;
        public DateTime ChangedAt { get; set; }
    }

    public class PharmacistOrderDetailsDto
    {
        public int OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string? CustomerPhone { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? RxReviewStatus { get; set; }
        public decimal TotalAmount { get; set; }
        public string? PaymentMethod { get; set; }
        public string? PaymentStatus { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<PharmacistOrderItemDto> Items { get; set; } = new();
        public List<OrderHistoryEntryDto> History { get; set; } = new();
        public List<string> AllowedNextStatuses { get; set; } = new();
        public bool RequiresRxReview => string.Equals(Status, "Pharmacist Review", StringComparison.OrdinalIgnoreCase);
    }

    public class RejectOrderDto
    {
        public int OrderId { get; set; }

        [Required(ErrorMessage = "Please give a reason for rejecting this order.")]
        [StringLength(500, MinimumLength = 5, ErrorMessage = "Reason must be 5 to 500 characters.")]
        public string Reason { get; set; } = string.Empty;
    }

    // ============ Medicine content review ============
    public class MedicineReviewItemDto
    {
        public int MedicineId { get; set; }
        public string NameEn { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string? PrescriptionType { get; set; }
        public string ContentStatus { get; set; } = "Pending";
        public string? ContentVersion { get; set; }
        public string? ReviewedBy { get; set; }
        public DateTime? ReviewedAt { get; set; }
    }

    public class MedicineReviewDetailsDto : MedicineReviewItemDto
    {
        public string? IntendedUse { get; set; }
        public string? SideEffects { get; set; }
        public string? Warnings { get; set; }
        public List<string> Ingredients { get; set; } = new();
        public List<string> Products { get; set; } = new();
    }
}

namespace Roshetta.BLL.ViewModels
{
    public class CatalogDetailsViewModel
    {
        public string? ImageUrl { get; set; }
        public int ProductId { get; set; }
        public int MedicineId { get; set; }
        public string NameEn { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string? BrandNameEn { get; set; }
        public string? BrandNameAr { get; set; }
        public string? Strength { get; set; }
        public string? DosageForm { get; set; }
        public string? PackSize { get; set; }
        public string? SKU { get; set; }
        public string? IntendedUse { get; set; }
        public string? SideEffects { get; set; }
        public string? Warnings { get; set; }
        public string? PrescriptionType { get; set; }
        public decimal? MinPrice { get; set; }
        public bool InStock { get; set; }
    }
}
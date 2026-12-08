namespace Roshetta.BLL.ViewModels
{
    public class CatalogItemViewModel
    {
        public string? ImageUrl { get; set; }
        public int ProductId { get; set; }
        public int MedicineId { get; set; }
        public string NameEn { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string? BrandNameEn { get; set; }
        public string? Strength { get; set; }
        public string? DosageForm { get; set; }
        public string? PackSize { get; set; }
        public decimal? MinPrice { get; set; }
        public bool InStock { get; set; }
        public string? PrescriptionType { get; set; }
    }
}

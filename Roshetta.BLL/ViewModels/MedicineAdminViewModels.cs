namespace Roshetta.BLL.ViewModels
{
    public class MedicineAdminListItemViewModel
    {
        public int MedicineId { get; set; }
        public string NameEn { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string? PrescriptionType { get; set; }
        public string? ContentStatus { get; set; }
        public string? ContentVersion { get; set; }
        public int ProductsCount { get; set; }
        public int ActiveProductsCount { get; set; }
    }

    public class MedicineAdminDetailsViewModel : MedicineFormViewModel
    {
        public int ProductsCount { get; set; }
        public int ActiveProductsCount { get; set; }
        public DateTime? ReviewedAt { get; set; }
    }
}
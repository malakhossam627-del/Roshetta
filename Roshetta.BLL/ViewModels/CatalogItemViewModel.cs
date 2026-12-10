using Roshetta.BLL.Services;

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
        public string? BrandNameAr { get; set; }
        public string? Strength { get; set; }
        public string? DosageForm { get; set; }
        public string? PackSize { get; set; }
        public decimal? MinPrice { get; set; }
        public bool InStock { get; set; }
        public string? PrescriptionType { get; set; }

        /// <summary>What the medicine is for. Shown on the details page, and searched from the catalogue.</summary>
        public string? IntendedUse { get; set; }

        /// <summary>Every field this medicine can be found by, joined for <see cref="Services.MedicineSearch"/>.</summary>
        public string SearchText => MedicineSearch.Haystack(
            NameEn, NameAr, BrandNameEn, BrandNameAr, Strength, DosageForm, PackSize, IntendedUse);
    }
}

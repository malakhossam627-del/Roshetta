using System.ComponentModel.DataAnnotations;

namespace Roshetta.BLL.ViewModels
{
    public class ProductFormViewModel : IValidatableObject
    {
        public int ProductId { get; set; }
        public int MedicineId { get; set; }
        public string? MedicineName { get; set; }

        [StringLength(255)]
        [Display(Name = "Brand name (English)")]
        public string? BrandNameEn { get; set; }

        [StringLength(255)]
        [Display(Name = "Brand name (Arabic)")]
        public string? BrandNameAr { get; set; }

        [StringLength(100)]
        public string? Strength { get; set; }

        [StringLength(100)]
        [Display(Name = "Dosage form")]
        public string? DosageForm { get; set; }

        [StringLength(100)]
        [Display(Name = "Pack size")]
        public string? PackSize { get; set; }

        [Required(ErrorMessage = "SKU is required")]
        [StringLength(100)]
        public string SKU { get; set; } = string.Empty;

        [Display(Name = "Active (visible in catalogue)")]
        public bool IsActive { get; set; } = true;

        [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "Price must be greater than 0")]
        [Display(Name = "Price (EGP)")]
        public decimal? Price { get; set; }

        [Range(0, 1000000, ErrorMessage = "Stock must be 0 or more")]
        [Display(Name = "Stock quantity")]
        public int? StockQuantity { get; set; }

        // Set by the controller after the file is saved. Never bound from the form.
        public string? ImageUrl { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (StockQuantity.HasValue && !Price.HasValue)
                yield return new ValidationResult("Price is required when stock is set.", new[] { nameof(Price) });
        }
    }

    public class ProductAdminListItemViewModel
    {
        public int ProductId { get; set; }
        public string? BrandNameEn { get; set; }
        public string? BrandNameAr { get; set; }
        public string? Strength { get; set; }
        public string? DosageForm { get; set; }
        public string? PackSize { get; set; }
        public string? SKU { get; set; }
        public bool IsActive { get; set; }
        public string? ImageUrl { get; set; }
    }

    public class ProductAdminListViewModel
    {
        public int MedicineId { get; set; }
        public string MedicineName { get; set; } = string.Empty;
        public List<ProductAdminListItemViewModel> Items { get; set; } = new();
    }
}
using System.ComponentModel.DataAnnotations;

namespace Roshetta.BLL.ViewModels
{
    // Add-medicine form = medicine fields + optional first product (image, price, stock)
    public class MedicineCreateViewModel : MedicineFormViewModel, IValidatableObject
    {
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

        [StringLength(100)]
        public string? SKU { get; set; }

        [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "Price must be greater than 0")]
        [Display(Name = "Price (EGP)")]
        public decimal? Price { get; set; }

        [Range(0, 1000000, ErrorMessage = "Stock must be 0 or more")]
        [Display(Name = "Stock quantity")]
        public int? StockQuantity { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (StockQuantity.HasValue && !Price.HasValue)
                yield return new ValidationResult("Price is required when stock is set.", new[] { nameof(Price) });
        }
    }
}
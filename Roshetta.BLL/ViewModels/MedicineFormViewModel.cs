using System.ComponentModel.DataAnnotations;

namespace Roshetta.BLL.ViewModels
{
    public class MedicineFormViewModel
    {
        public int MedicineId { get; set; }

        [Required(ErrorMessage = "English name is required")]
        [StringLength(255)]
        [Display(Name = "Name (English)")]
        public string NameEn { get; set; } = string.Empty;

        [Required(ErrorMessage = "Arabic name is required")]
        [StringLength(255)]
        [Display(Name = "Name (Arabic)")]
        public string NameAr { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Intended use")]
        public string? IntendedUse { get; set; }

        [Display(Name = "Side effects")]
        public string? SideEffects { get; set; }

        public string? Warnings { get; set; }

        [Required(ErrorMessage = "Choose a prescription type")]
        [RegularExpression("^(OTC|Rx)$", ErrorMessage = "Must be OTC or Rx")]
        [Display(Name = "Prescription type")]
        public string PrescriptionType { get; set; } = "OTC";

        [Required]
        [RegularExpression("^(Draft|Approved)$", ErrorMessage = "Must be Draft or Approved")]
        [Display(Name = "Content status")]
        public string ContentStatus { get; set; } = "Draft";

        [StringLength(50)]
        [Display(Name = "Content version")]
        public string? ContentVersion { get; set; }

        // Server-owned (filled from the DB, overwritten by the controller, never trusted from the form)
        public int ProductCount { get; set; }
        public int? SingleProductId { get; set; }
        public string? ImageUrl { get; set; }
    }
}
using System.ComponentModel.DataAnnotations;

namespace Roshetta.BLL.ViewModels
{
    public static class MedicineStatus
    {
        public static string Text(string? s) => string.IsNullOrWhiteSpace(s) ? "Draft" : s;

        public static string BadgeClass(string? s) => Text(s) switch
        {
            "Approved" => "badge-status-delivered",
            "Pending" => "badge-status-review",
            "Rejected" => "badge-status-cancelled",
            _ => "badge-status-placed"
        };

        public static bool CanSubmit(string? s) => Text(s) is "Draft" or "Rejected";
    }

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

        // Server-owned: changed only by Submit for review and the pharmacist review screen
        public string? ContentStatus { get; set; }

        [StringLength(50)]
        [Display(Name = "Content version")]
        public string? ContentVersion { get; set; }

        // Server-owned (filled from the DB, overwritten by the controller, never trusted from the form)
        public int ProductCount { get; set; }
        public int? SingleProductId { get; set; }
        public string? ImageUrl { get; set; }
    }
}
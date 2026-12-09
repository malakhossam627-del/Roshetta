using System.ComponentModel.DataAnnotations;

namespace Roshetta.BLL.DTOs
{
    public class AddressDto
    {
        public int AddressId { get; set; }
        public string? Governorate { get; set; }
        public string? City { get; set; }
        public string? Street { get; set; }
        public string? Building { get; set; }
        public bool IsDefault { get; set; }
    }

    public class AddressFormDto
    {
        [Required(ErrorMessage = "Governorate is required")]
        public string? Governorate { get; set; }

        [Required(ErrorMessage = "City is required")]
        [StringLength(100)]
        public string? City { get; set; }

        [Required(ErrorMessage = "Street is required")]
        [StringLength(200)]
        public string? Street { get; set; }

        [StringLength(50)]
        public string? Building { get; set; }

        public bool IsDefault { get; set; }
    }
}

using System.ComponentModel.DataAnnotations;

namespace Flight_Booking_System.ViewModels.Admin
{
    public class SettingsViewModel
    {
        [Required]
        [Range(typeof(decimal), "0.01", "1000000")]
        [Display(Name = "Price Per Kilometer (EGP)")]
        public decimal PricePerKm { get; set; }

        [Required]
        [Range(1, 720)]
        [Display(Name = "Booking Cutoff (Hours)")]
        public int BookingCutoffHours { get; set; } = 24;
    }
}

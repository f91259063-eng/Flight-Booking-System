
using Microsoft.AspNetCore.Mvc.Rendering;
using Flight_Booking_System.Models.ENUM;

namespace Flight_Booking_System.ViewModels.Admin
{
    public class AircraftScheduleViewModel
    {
        public int? AircraftId { get; set; }

        public List<SelectListItem> Aircrafts { get; set; } = new();

        public string? AircraftRegistrationNumber { get; set; }

        public string? AircraftModel { get; set; }

        public DateTime StartDate { get; set; } = DateTime.Today;

        public DateTime EndDate { get; set; } = DateTime.Today.AddDays(6);

        public List<int> Hours { get; set; } =
            Enumerable.Range(0, 24).ToList();

        public List<AircraftScheduleDayViewModel> Days { get; set; } = new();
    }

    public class AircraftScheduleDayViewModel
    {
        public DateTime Date { get; set; }

        public List<AircraftScheduleFlightViewModel> Flights { get; set; } = new();
    }

    public class AircraftScheduleFlightViewModel
    {
        public int FlightId { get; set; }

        public string FlightNumber { get; set; } = string.Empty;

        public string? DepartureAirport { get; set; }

        public string? ArrivalAirport { get; set; }

        public DateTime DepartureDateTime { get; set; }

        public DateTime ArrivalDateTime { get; set; }

        // Correct type: Enum instead of string
        public FlightStatus FlightStatus { get; set; }

        public double StartMinuteOfDay { get; set; }

        public double DurationMinutes { get; set; }
    }
}


using Flight_Booking_System.Models.ENUM;

namespace Flight_Booking_System.ViewModels.Admin
{
    public class AircraftScheduleViewModel
    {
        // Selected Aircraft
        public int AircraftId { get; set; }

        public string AircraftRegistrationNumber { get; set; }
            = string.Empty;

        public string AircraftModel { get; set; }
            = string.Empty;

        // Selected Period
        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        // Schedule Days
        public List<AircraftScheduleDayViewModel> Days { get; set; }
            = new();

        // Hour Headers: 00:00 - 23:00
        public List<int> Hours { get; set; } =
            Enumerable.Range(0, 24).ToList();
    }

    public class AircraftScheduleDayViewModel
    {
        public DateTime Date { get; set; }

        public string DayName =>
            Date.ToString("dddd");

        public List<AircraftScheduleFlightViewModel> Flights
        { get; set; } = new();
    }

    public class AircraftScheduleFlightViewModel
    {
        public int FlightId { get; set; }

        public string FlightNumber { get; set; }
            = string.Empty;

        public string DepartureAirport { get; set; }
            = string.Empty;

        public string ArrivalAirport { get; set; }
            = string.Empty;

        public DateTime DepartureDateTime { get; set; }

        public DateTime ArrivalDateTime { get; set; }

        public FlightStatus FlightStatus { get; set; }

        // Position and duration in the daily timeline
        public int StartMinuteOfDay { get; set; }

        public int DurationMinutes { get; set; }
    }
}

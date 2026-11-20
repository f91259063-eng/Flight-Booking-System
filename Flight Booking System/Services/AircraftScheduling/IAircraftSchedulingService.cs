
using Flight_Booking_System.Models;

namespace Flight_Booking_System.Services.AircraftScheduling
{
    public interface IAircraftSchedulingService
    {
        Task<string?> ValidateFlightAsync(
            int aircraftId,
            int airlineId,
            int routeId,
            DateTime departureDateTime,
            DateTime arrivalDateTime,
            int? excludeFlightId = null
        );

        Task<List<Flight>> GetAircraftScheduleAsync(
            int aircraftId,
            DateTime startDate,
            DateTime endDate
        );
    }
}


using Flight_Booking_System.Data;
using Flight_Booking_System.Models;
using Flight_Booking_System.Models.ENUM;
using Flight_Booking_System.Services.AircraftScheduling;
using Microsoft.EntityFrameworkCore;

namespace Flight_Booking_System.Services
{
    public class AircraftSchedulingService : IAircraftSchedulingService
    {
        private readonly ApplicationDbContext _context;

        private const int TurnaroundMinutes = 30;

        public AircraftSchedulingService(ApplicationDbContext context)
        {
            _context = context;
        }

        // =====================================
        // Validate Flight
        // =====================================

        public async Task<string?> ValidateFlightAsync(
            int aircraftId,
            int airlineId,
            int routeId,
            DateTime departureDateTime,
            DateTime arrivalDateTime,
            int? excludeFlightId = null)
        {
            // 1. Validate flight times.
            if (arrivalDateTime <= departureDateTime)
            {
                return "Arrival time must be later than departure time.";
            }

            // 2. Get aircraft.
            var aircraft = await _context.Aircrafts
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == aircraftId);

            if (aircraft == null)
            {
                return "Selected aircraft was not found.";
            }

            // 3. Validate airline.
            if (aircraft.AirlineId != airlineId)
            {
                return "The selected aircraft does not belong to the selected airline.";
            }

            // 4. Get selected route.
            var route = await _context.Routes
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == routeId);

            if (route == null)
            {
                return "Selected route was not found.";
            }

            // 5. Get all non-cancelled flights.
            var existingFlights = await _context.Flights
                .AsNoTracking()
                .Include(f => f.Route)
                .Where(f =>
                    f.AircraftId == aircraftId &&
                    f.FlightStatus != FlightStatus.Cancelled &&
                    (!excludeFlightId.HasValue ||
                     f.Id != excludeFlightId.Value))
                .OrderBy(f => f.DepartureDateTime)
                .ToListAsync();

            // 6. Check InProgress flights.
            var inProgressFlight = existingFlights.FirstOrDefault(f =>
                f.FlightStatus == FlightStatus.InProgress);

            if (inProgressFlight != null)
            {
                return $"Aircraft is assigned to flight {inProgressFlight.FlightNumber}, which is still in progress. Complete that flight first.";
            }

            // 7. Check invalid existing flight times.
            var invalidFlight = existingFlights.FirstOrDefault(f =>
                f.ArrivalDateTime <= f.DepartureDateTime);

            if (invalidFlight != null)
            {
                return $"Existing flight {invalidFlight.FlightNumber} has invalid departure and arrival times.";
            }

            // 8. Check overlapping flights.
            var overlappingFlight = existingFlights.FirstOrDefault(f =>
                departureDateTime < f.ArrivalDateTime &&
                arrivalDateTime > f.DepartureDateTime);

            if (overlappingFlight != null)
            {
                return $"Aircraft is already assigned to flight {overlappingFlight.FlightNumber} during this time.";
            }

            // 9. Find the nearest previous flight.
            var previousFlight = existingFlights
                .Where(f => f.DepartureDateTime < departureDateTime)
                .OrderByDescending(f => f.DepartureDateTime)
                .FirstOrDefault();

            // 10. Find the nearest next flight.
            var nextFlight = existingFlights
                .Where(f => f.DepartureDateTime >= arrivalDateTime)
                .OrderBy(f => f.DepartureDateTime)
                .FirstOrDefault();

            // 11. Determine aircraft location.
            int currentAirportId;

            if (previousFlight == null)
            {
                currentAirportId = aircraft.BaseAirportId;
            }
            else
            {
                if (previousFlight.Route == null)
                {
                    return "Previous flight route information is missing.";
                }

                if (previousFlight.ArrivalDateTime > departureDateTime)
                {
                    return $"Aircraft is still assigned to flight {previousFlight.FlightNumber}.";
                }

                var earliestDeparture = previousFlight.ArrivalDateTime
                    .AddMinutes(TurnaroundMinutes);

                if (departureDateTime < earliestDeparture)
                {
                    return $"Aircraft needs at least {TurnaroundMinutes} minutes between flights.";
                }

                currentAirportId = previousFlight.Route.ToAirportId;
            }

            // 12. Validate departure airport.
            if (currentAirportId != route.FromAirportId)
            {
                return $"Aircraft is at airport {currentAirportId}, but the selected route departs from airport {route.FromAirportId}.";
            }

            // 13. Validate next flight.
            if (nextFlight != null)
            {
                if (nextFlight.Route == null)
                {
                    return "Next flight route information is missing.";
                }

                if (route.ToAirportId != nextFlight.Route.FromAirportId)
                {
                    return "Aircraft will not be at the departure airport of its next scheduled flight.";
                }

                var earliestNextDeparture = arrivalDateTime
                    .AddMinutes(TurnaroundMinutes);

                if (nextFlight.DepartureDateTime < earliestNextDeparture)
                {
                    return $"Aircraft needs at least {TurnaroundMinutes} minutes before its next flight.";
                }
            }

            return null;
        }

        // =====================================
        // Get Aircraft Schedule
        // =====================================

        public async Task<List<Flight>> GetAircraftScheduleAsync(
            int aircraftId,
            DateTime startDate,
            DateTime endDate)
        {
            var periodStart = startDate.Date;
            var periodEnd = endDate.Date.AddDays(1);

            return await _context.Flights
                .AsNoTracking()
                .Include(f => f.Route)
                    .ThenInclude(r => r.FromAirport)
                .Include(f => f.Route)
                    .ThenInclude(r => r.ToAirport)
                .Where(f =>
                    f.AircraftId == aircraftId &&
                    f.FlightStatus != FlightStatus.Cancelled &&
                    f.DepartureDateTime < periodEnd &&
                    f.ArrivalDateTime > periodStart)
                .OrderBy(f => f.DepartureDateTime)
                .ToListAsync();
        }
    }
}

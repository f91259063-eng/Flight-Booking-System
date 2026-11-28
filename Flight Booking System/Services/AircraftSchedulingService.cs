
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
            // Validate flight times
            if (arrivalDateTime <= departureDateTime)
            {
                return "Arrival time must be later than departure time.";
            }

            // Get aircraft
            var aircraft = await _context.Aircrafts
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == aircraftId);

            if (aircraft == null)
            {
                return "Selected aircraft was not found.";
            }

            // Validate airline
            if (aircraft.AirlineId != airlineId)
            {
                return "The selected aircraft does not belong to the selected airline.";
            }

            // Get route
            var route = await _context.Routes
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == routeId);

            if (route == null)
            {
                return "Selected route was not found.";
            }

            // Get all non-cancelled flights for this aircraft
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

            // =====================================
            // Check overlapping flights
            // =====================================

            var overlappingFlight = existingFlights.FirstOrDefault(f =>
                departureDateTime < f.ArrivalDateTime &&
                arrivalDateTime > f.DepartureDateTime);

            if (overlappingFlight != null)
            {
                return $"Aircraft is already assigned to flight {overlappingFlight.FlightNumber} during this time.";
            }

            // =====================================
            // Get previous flight
            // =====================================

            var previousFlight = existingFlights
                .Where(f => f.DepartureDateTime < departureDateTime)
                .OrderByDescending(f => f.DepartureDateTime)
                .FirstOrDefault();

            // =====================================
            // Get next flight
            // =====================================

            var nextFlight = existingFlights
                .Where(f => f.DepartureDateTime >= departureDateTime)
                .OrderBy(f => f.DepartureDateTime)
                .FirstOrDefault();

            // =====================================
            // Validate departure airport
            // =====================================

            if (previousFlight != null)
            {
                if (previousFlight.Route == null)
                {
                    return "Previous flight route information is missing.";
                }

                // Aircraft must arrive at the departure airport
                // of the new flight.
                if (previousFlight.Route.ToAirportId != route.FromAirportId)
                {
                    return "Aircraft is not available at the departure airport. It must arrive at this airport first.";
                }

                // Minimum turnaround time
                var earliestDeparture = previousFlight.ArrivalDateTime
                    .AddMinutes(TurnaroundMinutes);

                if (departureDateTime < earliestDeparture)
                {
                    return $"Aircraft needs at least {TurnaroundMinutes} minutes between flights.";
                }
            }
            else
            {
                // First flight must start from the aircraft base airport.
                if (aircraft.BaseAirportId != route.FromAirportId)
                {
                    return "Aircraft must start its first flight from its base airport.";
                }
            }

            // =====================================
            // Validate next flight
            // =====================================

            if (nextFlight != null)
            {
                if (nextFlight.Route == null)
                {
                    return "Next flight route information is missing.";
                }

                // New flight must arrive where the next flight departs.
                if (route.ToAirportId != nextFlight.Route.FromAirportId)
                {
                    return "Aircraft will not be at the departure airport of its next scheduled flight.";
                }

                // Minimum turnaround time before the next flight.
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

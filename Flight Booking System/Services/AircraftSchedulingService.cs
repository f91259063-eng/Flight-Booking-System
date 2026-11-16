


    using Flight_Booking_System.Data;
    using Flight_Booking_System.Models;
    using Flight_Booking_System.Models.ENUM;
   
    using global::Flight_Booking_System.Data;
    using global::Flight_Booking_System.Models.ENUM;
    using global::Flight_Booking_System.Services.AircraftScheduling;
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

            public async Task<string?> ValidateFlightAsync(
                int aircraftId,
                int airlineId,
                int routeId,
                DateTime departureDateTime,
                DateTime arrivalDateTime,
                int? excludeFlightId = null)
            {
                // 1. Validate flight time
                if (arrivalDateTime <= departureDateTime)
                {
                    return "Arrival time must be later than departure time.";
                }

                // 2. Get aircraft
                var aircraft = await _context.Aircrafts
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.Id == aircraftId);

                if (aircraft == null)
                {
                    return "Selected aircraft was not found.";
                }

                // 3. Check aircraft airline
                if (aircraft.AirlineId != airlineId)
                {
                    return "The selected aircraft does not belong to the selected airline.";
                }

                // 4. Get route and airports
                var route = await _context.Routes
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.Id == routeId);

                if (route == null)
                {
                    return "Selected route was not found.";
                }

                // 5. Get all non-cancelled flights for this aircraft
                // Completed flights are included because they determine
                // the aircraft's location after arrival.
                var existingFlights = await _context.Flights
                    .AsNoTracking()
                    .Include(f => f.Route)
                    .Where(f =>
                        f.AircraftId == aircraftId &&
                        f.FlightStatus != FlightStatus.Cancelled &&
                        (!excludeFlightId.HasValue || f.Id != excludeFlightId.Value))
                    .OrderBy(f => f.DepartureDateTime)
                    .ToListAsync();

                // 6. Check time overlap with every existing flight
                var overlappingFlight = existingFlights.FirstOrDefault(f =>
                    departureDateTime < f.ArrivalDateTime &&
                    arrivalDateTime > f.DepartureDateTime);

                if (overlappingFlight != null)
                {
                    return $"Aircraft is already assigned to flight {overlappingFlight.FlightNumber} during this time.";
                }

                // 7. Find the previous flight
                var previousFlight = existingFlights
                    .Where(f => f.DepartureDateTime < departureDateTime)
                    .OrderByDescending(f => f.DepartureDateTime)
                    .FirstOrDefault();

                // 8. Find the next flight
                var nextFlight = existingFlights
                    .Where(f => f.DepartureDateTime >= departureDateTime)
                    .OrderBy(f => f.DepartureDateTime)
                    .FirstOrDefault();

                // 9. Validate previous flight location and turnaround
                if (previousFlight != null)
                {
                    if (previousFlight.Route == null)
                    {
                        return "Previous flight route information is missing.";
                    }

                    if (previousFlight.Route.ToAirportId != route.FromAirportId)
                    {
                        return "Aircraft is not available at the departure airport. It must arrive at this airport first.";
                    }

                    var earliestDeparture = previousFlight.ArrivalDateTime
                        .AddMinutes(TurnaroundMinutes);

                    if (departureDateTime < earliestDeparture)
                    {
                        return $"Aircraft needs at least {TurnaroundMinutes} minutes between flights.";
                    }
                }

                // 10. Validate next flight location and turnaround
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
        }
    }


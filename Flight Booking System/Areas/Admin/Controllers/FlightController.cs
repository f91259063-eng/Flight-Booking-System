
using Flight_Booking_System.Data;
using Flight_Booking_System.Models;
using Flight_Booking_System.Models.ENUM;
using Flight_Booking_System.ModelsServices;
using Flight_Booking_System.Repositories;
using Flight_Booking_System.Services.AircraftScheduling;
using Flight_Booking_System.Services.Rewards;
using Flight_Booking_System.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Flight_Booking_System.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class FlightController : Controller
    {
        private readonly IRepository<Flight> _repository;
        private readonly ApplicationDbContext _context;
        private readonly IActivityLogService _activityLogService;
        private readonly IRewardService _rewardService;
        private readonly IAircraftSchedulingService _aircraftSchedulingService;

        public FlightController(
            IRepository<Flight> repository,
            ApplicationDbContext context,
            IActivityLogService activityLogService,
            IRewardService rewardService,
            IAircraftSchedulingService aircraftSchedulingService)
        {
            _repository = repository;
            _context = context;
            _activityLogService = activityLogService;
            _rewardService = rewardService;
            _aircraftSchedulingService = aircraftSchedulingService;
        }

        // =====================================
        // Load Dropdowns
        // =====================================

        private async Task LoadDropdowns(
            int? aircraftId = null, 
            int? airlineId = null,
            int? routeId = null)
        {
            var aircrafts = await _context.Aircrafts
                .AsNoTracking()
                .ToListAsync();

            ViewBag.Aircrafts = new SelectList(
                aircrafts.Select(a => new
                {
                    a.Id,
                    DisplayName =
                        $"{a.RegistrationNumber} - {a.Model} - Capacity: {a.Capacity}"
                }),
                "Id",
                "DisplayName",
                aircraftId
            );

            var airlines = await _context.Airlines
                .AsNoTracking()
                .ToListAsync();

            ViewBag.Airlines = new SelectList(
                airlines,
                "Id",
                "Name",
                airlineId
            );

            var routes = await _context.Routes
                .Include(r => r.FromAirport)
                .Include(r => r.ToAirport)
                .AsNoTracking()
                .ToListAsync();

            ViewBag.Routes = new SelectList(
                routes.Select(r => new
                {
                    r.Id,
                    DisplayName =
                        $"{r.FromAirport?.Name ?? "Undefined"} " +
                        "→ " +
                        $"{r.ToAirport?.Name ?? "Undefined"} " +
                        $"- Distance: {r.Distance}"
                }),
                "Id",
                "DisplayName",
                routeId
            );
        }

        // =====================================
        // Index
        // =====================================

        // GET: Admin/Flight
        public async Task<IActionResult> Index()
        {
            var flights = await _context.Flights
                .Include(f => f.Aircraft)
                .Include(f => f.Airline)
                .Include(f => f.Route)
                    .ThenInclude(r => r.FromAirport)
                .Include(f => f.Route)
                    .ThenInclude(r => r.ToAirport)
                .AsNoTracking()
                .ToListAsync();

            return View(flights);
        }

        // =====================================
        // Aircraft Schedule
        // =====================================

        // GET: Admin/Flight/Schedule
        [HttpGet]
        public async Task<IActionResult> Schedule(
            int? aircraftId,
            DateTime? startDate,
            DateTime? endDate)
        {
            var aircrafts = await _context.Aircrafts
                .AsNoTracking()
                .OrderBy(a => a.RegistrationNumber)
                .ToListAsync();

            ViewBag.Aircrafts = new SelectList(
                aircrafts.Select(a => new
                {
                    a.Id,
                    DisplayName = $"{a.RegistrationNumber} - {a.Model}"
                }),
                "Id",
                "DisplayName",
                aircraftId
            );

            var model = new AircraftScheduleViewModel
            {
                StartDate = startDate?.Date ?? DateTime.Today,
                EndDate = endDate?.Date ?? DateTime.Today.AddDays(6)
            };

            if (model.EndDate < model.StartDate)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "End date must be greater than or equal to start date."
                );

                return View(model);
            }

            // Maximum period: 90 days
            if ((model.EndDate - model.StartDate).TotalDays > 89)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Please select a period of 90 days or less."
                );

                return View(model);
            }

            if (!aircraftId.HasValue)
                return View(model);

            var aircraft = aircrafts.FirstOrDefault(
                a => a.Id == aircraftId.Value
            );

            if (aircraft == null)
                return NotFound();

            model.AircraftId = aircraft.Id;
            model.AircraftRegistrationNumber =
                aircraft.RegistrationNumber;

            model.AircraftModel = aircraft.Model;

            var flights = await _aircraftSchedulingService
                .GetAircraftScheduleAsync(
                    aircraftId.Value,
                    model.StartDate,
                    model.EndDate
                );

            for (
                var date = model.StartDate.Date;
                date <= model.EndDate.Date;
                date = date.AddDays(1))
            {
                var day = new AircraftScheduleDayViewModel
                {
                    Date = date
                };

                var dayStart = date;
                var dayEnd = date.AddDays(1);

                foreach (var flight in flights.Where(f =>
                    f.DepartureDateTime < dayEnd &&
                    f.ArrivalDateTime > dayStart))
                {
                    var visibleStart =
                        flight.DepartureDateTime < dayStart
                            ? dayStart
                            : flight.DepartureDateTime;

                    var visibleEnd =
                        flight.ArrivalDateTime > dayEnd
                            ? dayEnd
                            : flight.ArrivalDateTime;

                    day.Flights.Add(
                        new AircraftScheduleFlightViewModel
                        {
                            FlightId = flight.Id,
                            FlightNumber = flight.FlightNumber,

                            DepartureAirport =
                                flight.Route?.FromAirport?.Name
                                ?? "Unknown",

                            ArrivalAirport =
                                flight.Route?.ToAirport?.Name
                                ?? "Unknown",

                            DepartureDateTime =
                                flight.DepartureDateTime,

                            ArrivalDateTime =
                                flight.ArrivalDateTime,

                            FlightStatus = flight.FlightStatus,

                            StartMinuteOfDay =
                                (int)(visibleStart - dayStart).TotalMinutes,

                            DurationMinutes =
                                (int)(visibleEnd - visibleStart).TotalMinutes
                        }
                    );
                }

                model.Days.Add(day);
            }

            return View(model);
        }

        // =====================================
        // Create
        // =====================================

        // GET: Admin/Flight/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();
            return View();
        }

        // =====================================
        // Get Available Aircrafts - AJAX
        // =====================================

        // GET: Admin/Flight/GetAvailableAircrafts

        // GET: Admin/Flight/GetAvailableAircrafts
        [HttpGet]
        public async Task<IActionResult> GetAvailableAircrafts(
            int airlineId,
            int routeId,
            DateTime departureDateTime,
            DateTime arrivalDateTime,
            FlightStatus flightStatus = FlightStatus.Scheduled)
        {
            if (airlineId <= 0 || routeId <= 0)
            {
                return Json(new
                {
                    success = false,
                    message = "Please select airline and route.",
                    aircrafts = Array.Empty<object>()
                });
            }

            if (departureDateTime == default ||
                arrivalDateTime == default ||
                arrivalDateTime <= departureDateTime)
            {
                return Json(new
                {
                    success = false,
                    message = "Please enter valid departure and arrival dates.",
                    aircrafts = Array.Empty<object>()
                });
            }

            var route = await _context.Routes
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == routeId);

            if (route == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Selected route was not found.",
                    aircrafts = Array.Empty<object>()
                });
            }

            var companyAircrafts = await _context.Aircrafts
                .AsNoTracking()
                .Where(a => a.AirlineId == airlineId)
                .OrderBy(a => a.RegistrationNumber)
                .ToListAsync();

            var availableAircrafts = new List<object>();
            var rejectedAircrafts = new List<string>();

            foreach (var aircraft in companyAircrafts)
            {
                if (flightStatus == FlightStatus.Cancelled)
                {
                    availableAircrafts.Add(new
                    {
                        id = aircraft.Id,
                        displayName = $"{aircraft.RegistrationNumber} - {aircraft.Model} - Capacity: {aircraft.Capacity}"
                    });

                    continue;
                }

                var schedulingError =
                    await _aircraftSchedulingService.ValidateFlightAsync(
                        aircraft.Id,
                        airlineId,
                        routeId,
                        departureDateTime,
                        arrivalDateTime
                    );

                if (string.IsNullOrWhiteSpace(schedulingError))
                {
                    availableAircrafts.Add(new
                    {
                        id = aircraft.Id,
                        displayName = $"{aircraft.RegistrationNumber} - {aircraft.Model} - Capacity: {aircraft.Capacity}"
                    });
                }
                else
                {
                    rejectedAircrafts.Add(
                        $"Aircraft {aircraft.RegistrationNumber}: {schedulingError}"
                    );
                }
            }

            var message = availableAircrafts.Count > 0
                ? "Available aircrafts loaded successfully."
                : rejectedAircrafts.Count > 0
                    ? string.Join(" | ", rejectedAircrafts)
                    : "No aircrafts found for this airline.";

            return Json(new
            {
                success = true,
                message,
                aircrafts = availableAircrafts,
                rejectedAircrafts
            });
        }


        // =====================================
        // Get Aircraft Schedule - AJAX
        // =====================================

        // GET: Admin/Flight/GetAircraftSchedule
        [HttpGet]
        public async Task<IActionResult> GetAircraftSchedule(
            int aircraftId)
        {
            if (aircraftId <= 0)
                return BadRequest("Invalid aircraft.");

            var aircraftExists = await _context.Aircrafts
                .AnyAsync(a => a.Id == aircraftId);

            if (!aircraftExists)
                return NotFound("Aircraft not found.");

            var startDate = DateTime.Today;
            var endDate = startDate.AddDays(6);

            var flights = await _aircraftSchedulingService
                .GetAircraftScheduleAsync(
                    aircraftId,
                    startDate,
                    endDate
                );

            var result = flights.Select(f => new
            {
                flightId = f.Id,
                flightNumber = f.FlightNumber,

                departureDateTime =
                    f.DepartureDateTime.ToString("yyyy-MM-ddTHH:mm"),

                arrivalDateTime =
                    f.ArrivalDateTime.ToString("yyyy-MM-ddTHH:mm"),

                departureAirport =
                    f.Route?.FromAirport?.Name ?? "Unknown",

                arrivalAirport =
                    f.Route?.ToAirport?.Name ?? "Unknown",

                status = f.FlightStatus.ToString()
            });

            return Json(result);
        }

        // =====================================
        // Create - POST
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Flight flight)
        {
            if (!ModelState.IsValid)
            {
                await LoadDropdowns(
                    flight.AircraftId,
                    flight.AirlineId,
                    flight.RouteId
                );

                return View(flight);
            }

            // Calculate day of week from departure date.
            flight.DayOfWeek = flight.DepartureDateTime.DayOfWeek;

            // Validate aircraft schedule.
            // Cancelled flights do not occupy the aircraft.
            if (flight.FlightStatus != FlightStatus.Cancelled)
            {
                var schedulingError =
                    await _aircraftSchedulingService.ValidateFlightAsync(
                        flight.AircraftId,
                        flight.AirlineId,
                        flight.RouteId,
                        flight.DepartureDateTime,
                        flight.ArrivalDateTime
                    );

                if (!string.IsNullOrEmpty(schedulingError))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        schedulingError
                    );

                    await LoadDropdowns(
                        flight.AircraftId,
                        flight.AirlineId,
                        flight.RouteId
                    );

                    return View(flight);
                }
            }

            await _repository.InsertAsync(flight);

            var result = await _repository.CommitAsync();

            if (result > 0)
            {
                await _activityLogService.LogAsync(
                    nameof(FlightController),
                    nameof(Create),
                    nameof(Flight),
                    flight.Id.ToString(),
                    $"Created flight {flight.FlightNumber}. " +
                    $"Status: {flight.FlightStatus}"
                );

                TempData["Success"] =
                    "Flight created successfully.";
            }
            else
            {
                TempData["Error"] =
                    "Failed to create flight.";
            }

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // Edit
        // =====================================

        // GET: Admin/Flight/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var flight = await _context.Flights
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.Id == id);

            if (flight == null)
                return NotFound();

            await LoadDropdowns(
                flight.AircraftId,
                flight.AirlineId,
                flight.RouteId
            );

            return View(flight);
        }

        // =====================================
        // Check Flight Availability - AJAX
        // =====================================

        // GET: Admin/Flight/CheckAvailability
        [HttpGet]
        public async Task<IActionResult> CheckAvailability(
            int aircraftId,
            int airlineId,
            int routeId,
            DateTime departureDateTime,
            DateTime arrivalDateTime,
            FlightStatus flightStatus = FlightStatus.Scheduled)
        {
            if (aircraftId <= 0 || airlineId <= 0 || routeId <= 0)
            {
                return Json(new
                {
                    available = false,
                    message = "Please select the aircraft, airline, and route."
                });
            }

            if (departureDateTime == default ||
                arrivalDateTime == default)
            {
                return Json(new
                {
                    available = false,
                    message = "Please enter valid departure and arrival dates."
                });
            }

            if (arrivalDateTime <= departureDateTime)
            {
                return Json(new
                {
                    available = false,
                    message = "Arrival date and time must be after departure."
                });
            }

            var aircraft = await _context.Aircrafts
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == aircraftId);

            if (aircraft == null)
            {
                return Json(new
                {
                    available = false,
                    message = "Selected aircraft was not found."
                });
            }

            if (aircraft.AirlineId != airlineId)
            {
                return Json(new
                {
                    available = false,
                    message = "The selected aircraft does not belong to the selected airline."
                });
            }

            var routeExists = await _context.Routes
                .AsNoTracking()
                .AnyAsync(r => r.Id == routeId);

            if (!routeExists)
            {
                return Json(new
                {
                    available = false,
                    message = "Selected route was not found."
                });
            }

            if (flightStatus != FlightStatus.Cancelled)
            {
                var schedulingError =
                    await _aircraftSchedulingService.ValidateFlightAsync(
                        aircraftId,
                        airlineId,
                        routeId,
                        departureDateTime,
                        arrivalDateTime
                    );

                if (!string.IsNullOrWhiteSpace(schedulingError))
                {
                    return Json(new
                    {
                        available = false,
                        message = schedulingError
                    });
                }
            }

            return Json(new
            {
                available = true,
                message = flightStatus == FlightStatus.Cancelled
                    ? "Cancelled flight does not occupy the aircraft."
                    : "Aircraft is available for the selected schedule."
            });
        }

        // =====================================
        // Edit - POST
        // =====================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            Flight flight)
        {
            if (id != flight.Id)
                return NotFound();

            if (!ModelState.IsValid)
            {
                await LoadDropdowns(
                    flight.AircraftId,
                    flight.AirlineId,
                    flight.RouteId
                );

                return View(flight);
            }

            var existingFlight = await _repository.GetOneAsync(
                f => f.Id == id
            );

            if (existingFlight == null)
                return NotFound();

            // Validate aircraft schedule.
            // Exclude the current flight from schedule validation.
            // Cancelled flights do not occupy the aircraft.
            if (flight.FlightStatus != FlightStatus.Cancelled)
            {
                var schedulingError =
                    await _aircraftSchedulingService.ValidateFlightAsync(
                        flight.AircraftId,
                        flight.AirlineId,
                        flight.RouteId,
                        flight.DepartureDateTime,
                        flight.ArrivalDateTime,
                        id
                    );

                if (!string.IsNullOrEmpty(schedulingError))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        schedulingError
                    );

                    await LoadDropdowns(
                        flight.AircraftId,
                        flight.AirlineId,
                        flight.RouteId
                    );

                    return View(flight);
                }
            }

            // Save old values.
            var oldStatus = existingFlight.FlightStatus;
            var oldFlightNumber = existingFlight.FlightNumber;

            // Update flight.
            existingFlight.AircraftId = flight.AircraftId;
            existingFlight.AirlineId = flight.AirlineId;
            existingFlight.RouteId = flight.RouteId;
            existingFlight.FlightNumber = flight.FlightNumber;
            existingFlight.FlightStatus = flight.FlightStatus;

            existingFlight.DepartureDateTime =
                flight.DepartureDateTime;

            existingFlight.ArrivalDateTime =
                flight.ArrivalDateTime;

            // Calculate day of week from departure date.
            existingFlight.DayOfWeek =
                flight.DepartureDateTime.DayOfWeek;

            _repository.Update(existingFlight);

            var result = await _repository.CommitAsync();

            if (result <= 0)
            {
                TempData["Error"] =
                    "Failed to update flight.";

                return RedirectToAction(nameof(Index));
            }

            // Activity Log.
            await _activityLogService.LogAsync(
                nameof(FlightController),
                nameof(Edit),
                nameof(Flight),
                existingFlight.Id.ToString(),
                $"Updated flight {oldFlightNumber}. " +
                $"Status changed from {oldStatus} " +
                $"to {existingFlight.FlightStatus}."
            );

            TempData["Success"] =
                "Flight updated successfully.";

            // =====================================
            // Reward Points
            // =====================================

            // Earn points only when status changes
            // from another status to Completed.

            if (oldStatus != FlightStatus.Completed &&
                existingFlight.FlightStatus == FlightStatus.Completed)
            {
                // Get bookings connected to this flight.
                var bookingIds = await _context.Tickets
                    .AsNoTracking()
                    .Where(t => t.FlightId == existingFlight.Id)
                    .Select(t => t.BookingId)
                    .Distinct()
                    .ToListAsync();

                // Only confirmed bookings.
                var bookings = await _context.Bookings
                    .AsNoTracking()
                    .Where(b =>
                        bookingIds.Contains(b.Id) &&
                        b.Status == "Confirmed")
                    .Select(b => new
                    {
                        b.Id,
                        b.UserId
                    })
                    .ToListAsync();

                int earnedCount = 0;
                int failedCount = 0;

                foreach (var booking in bookings)
                {
                    try
                    {
                        bool earned =
                            await _rewardService.EarnPointsAsync(
                                booking.UserId,
                                booking.Id
                            );

                        if (earned)
                            earnedCount++;
                    }
                    catch
                    {
                        failedCount++;
                    }
                }

                TempData["Success"] =
                    $"Flight completed successfully. " +
                    $"Reward points awarded to {earnedCount} booking(s).";

                if (failedCount > 0)
                {
                    TempData["Warning"] =
                        $"Reward processing failed for {failedCount} booking(s).";
                }
            }

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // Delete
        // =====================================

        // GET: Admin/Flight/Delete/5
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var flight = await _context.Flights
                .Include(f => f.Aircraft)
                .Include(f => f.Airline)
                .Include(f => f.Route)
                    .ThenInclude(r => r.FromAirport)
                .Include(f => f.Route)
                    .ThenInclude(r => r.ToAirport)
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.Id == id);

            if (flight == null)
                return NotFound();

            return View(flight);
        }

        // POST: Admin/Flight/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var flight = await _repository.GetOneAsync(
                f => f.Id == id
            );

            if (flight == null)
                return NotFound();

            // Prevent deleting flights linked to tickets.
            var hasTickets = await _context.Tickets
                .AnyAsync(t => t.FlightId == id);

            if (hasTickets)
            {
                TempData["Error"] =
                    "This flight cannot be deleted because it has booked tickets. Cancel the flight instead.";

                return RedirectToAction(nameof(Index));
            }

            // Save information before deleting.
            var flightNumber = flight.FlightNumber;
            var flightStatus = flight.FlightStatus;

            _repository.Delete(flight);

            var result = await _repository.CommitAsync();

            if (result > 0)
            {
                await _activityLogService.LogAsync(
                    nameof(FlightController),
                    "Delete",
                    nameof(Flight),
                    id.ToString(),
                    $"Deleted flight {flightNumber}. " +
                    $"Previous status: {flightStatus}"
                );

                TempData["Success"] =
                    "Flight deleted successfully.";
            }
            else
            {
                TempData["Error"] =
                    "Failed to delete flight.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}

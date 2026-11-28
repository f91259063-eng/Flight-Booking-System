
using System.Linq.Expressions;

using Flight_Booking_System.Models;
using Flight_Booking_System.ModelsServices;
using Flight_Booking_System.Repositories;
using Flight_Booking_System.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Flight_Booking_System.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AircraftsController : Controller
    {
        private readonly IRepository<Aircraft> _repositoryAircraft;
        private readonly IRepository<Airline> _repositoryAirline;
        private readonly IRepository<AirPort> _repositoryAirPort;
        private readonly IRepository<AircraftClass> _repositoryAircraftClass;
        private readonly IRepository<Seat> _repositorySeat;
        private readonly IActivityLogService _activityLogService;

        public AircraftsController(
            IRepository<Aircraft> repositoryAircraft,
            IRepository<Airline> repositoryAirline,
            IRepository<AirPort> repositoryAirPort,
            IRepository<AircraftClass> repositoryAircraftClass,
            IRepository<Seat> repositorySeat,
            IActivityLogService activityLogService)
        {
            _repositoryAircraft = repositoryAircraft;
            _repositoryAirline = repositoryAirline;
            _repositoryAirPort = repositoryAirPort;
            _repositoryAircraftClass = repositoryAircraftClass;
            _repositorySeat = repositorySeat;
            _activityLogService = activityLogService;
        }

        // Load dropdown lists
        private async Task LoadDropdowns()
        {
            ViewBag.Airlines = await _repositoryAirline.GetAllAsync();
            ViewBag.AirPorts = await _repositoryAirPort.GetAllAsync();
        }

        // Validate selected airport
        private async Task<bool> AirportExists(int airportId)
        {
            if (airportId <= 0)
                return false;

            var airport = await _repositoryAirPort.GetOneAsync(
                x => x.Id == airportId);

            return airport != null;
        }

        // GET: Admin/Aircrafts
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var aircrafts = await _repositoryAircraft.GetAllAsync(
                includes: new Expression<Func<Aircraft, object>>[]
                {
                    x => x.Airline!,
                    x => x.BaseAirport!
                });

            return View(aircrafts);
        }

        // GET: Admin/Aircrafts/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var aircraft = await _repositoryAircraft.GetOneAsync(
                x => x.Id == id,
                new Expression<Func<Aircraft, object>>[]
                {
                    x => x.Airline!,
                    x => x.BaseAirport!
                });

            if (aircraft == null)
                return NotFound();

            var aircraftClasses = await _repositoryAircraftClass.GetAllAsync(
                x => x.AircraftId == id,
                new Expression<Func<AircraftClass, object>>[]
                {
                    x => x.Class!
                });

            var model = new AircraftSeatsViewModel
            {
                Id = aircraft.Id,
                RegistrationNumber = aircraft.RegistrationNumber,
                Model = aircraft.Model,
                Capacity = aircraft.Capacity,
                AirlineName = aircraft.Airline?.Name ?? "Not specified",

                // Base Airport
                BaseAirportName = aircraft.BaseAirport?.Name ?? "Not specified"
            };

            foreach (var aircraftClass in aircraftClasses)
            {
                var seats = await _repositorySeat.GetAllAsync(
                    x => x.AircraftClassId == aircraftClass.ID);

                model.Classes.Add(new AircraftClassSeatsViewModel
                {
                    AircraftClassId = aircraftClass.ID,
                    ClassName = aircraftClass.Class?.Name ?? "Not specified",
                    NumberOfSeats = aircraftClass.NumberOfSeats,
                    Seats = seats
                        .OrderBy(s => s.SeatNumber)
                        .ToList()
                });
            }

            return View(model);
        }

        // GET: Admin/Aircrafts/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();
            return View();
        }

        // POST: Admin/Aircrafts/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Aircraft aircraft)
        {
            if (!await AirportExists(aircraft.BaseAirportId))
            {
                ModelState.AddModelError(
                    nameof(aircraft.BaseAirportId),
                    "Please select a valid base airport.");
            }

            if (!ModelState.IsValid)
            {
                await LoadDropdowns();
                return View(aircraft);
            }

            await _repositoryAircraft.InsertAsync(aircraft);

            var result = await _repositoryAircraft.CommitAsync();

            if (result <= 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Unable to save the aircraft.");

                await LoadDropdowns();
                return View(aircraft);
            }

            await _activityLogService.LogAsync(
                "AircraftsController",
                "Create",
                "Aircraft",
                aircraft.Id.ToString(),
                $"Created aircraft: {aircraft.Model}, " +
                $"Registration: {aircraft.RegistrationNumber}, " +
                $"Capacity: {aircraft.Capacity}, " +
                $"Base Airport ID: {aircraft.BaseAirportId}."
            );

            TempData["Success"] = "Aircraft created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Admin/Aircrafts/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var aircraft = await _repositoryAircraft.GetOneAsync(
                x => x.Id == id);

            if (aircraft == null)
                return NotFound();

            await LoadDropdowns();

            return View(aircraft);
        }

        // POST: Admin/Aircrafts/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Aircraft aircraft)
        {
            if (id != aircraft.Id)
                return NotFound();

            if (!await AirportExists(aircraft.BaseAirportId))
            {
                ModelState.AddModelError(
                    nameof(aircraft.BaseAirportId),
                    "Please select a valid base airport.");
            }

            if (!ModelState.IsValid)
            {
                await LoadDropdowns();
                return View(aircraft);
            }

            var existingAircraft = await _repositoryAircraft.GetOneAsync(
                x => x.Id == id);

            if (existingAircraft == null)
                return NotFound();

            // Prevent capacity from becoming smaller than allocated seats.
            var aircraftClasses = await _repositoryAircraftClass.GetAllAsync(
                x => x.AircraftId == id);

            var allocatedSeats = aircraftClasses.Sum(
                x => x.NumberOfSeats);

            if (aircraft.Capacity < allocatedSeats)
            {
                ModelState.AddModelError(
                    nameof(aircraft.Capacity),
                    $"Capacity cannot be less than the {allocatedSeats} " +
                    "seats already allocated to this aircraft.");

                await LoadDropdowns();
                return View(aircraft);
            }

            existingAircraft.AirlineId = aircraft.AirlineId;
            existingAircraft.BaseAirportId = aircraft.BaseAirportId;
            existingAircraft.RegistrationNumber = aircraft.RegistrationNumber;
            existingAircraft.Model = aircraft.Model;
            existingAircraft.Capacity = aircraft.Capacity;

            await _repositoryAircraft.CommitAsync();

            await _activityLogService.LogAsync(
                "AircraftsController",
                "Edit",
                "Aircraft",
                existingAircraft.Id.ToString(),
                $"Updated aircraft: {existingAircraft.Model}, " +
                $"Registration: {existingAircraft.RegistrationNumber}, " +
                $"Capacity: {existingAircraft.Capacity}, " +
                $"Base Airport ID: {existingAircraft.BaseAirportId}."
            );

            TempData["Success"] = "Aircraft updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Admin/Aircrafts/Delete/5
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var aircraft = await _repositoryAircraft.GetOneAsync(
                x => x.Id == id);

            if (aircraft == null)
                return NotFound();

            return View(aircraft);
        }

        // POST: Admin/Aircrafts/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var aircraft = await _repositoryAircraft.GetOneAsync(
                x => x.Id == id);

            if (aircraft == null)
                return NotFound();

            // Save details before deletion for the audit log.
            var aircraftId = aircraft.Id.ToString();
            var aircraftModel = aircraft.Model;
            var registrationNumber = aircraft.RegistrationNumber;

            try
            {
                _repositoryAircraft.Delete(aircraft);

                var result = await _repositoryAircraft.CommitAsync();

                if (result <= 0)
                {
                    TempData["Error"] =
                        "Unable to delete the aircraft. It may be referenced by other records.";

                    return RedirectToAction(nameof(Index));
                }

                await _activityLogService.LogAsync(
                    "AircraftsController",
                    "Delete",
                    "Aircraft",
                    aircraftId,
                    $"Deleted aircraft: {aircraftModel}, " +
                    $"Registration: {registrationNumber}."
                );

                TempData["Success"] = "Aircraft deleted successfully.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "Unable to delete the aircraft because it is referenced by other records.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}

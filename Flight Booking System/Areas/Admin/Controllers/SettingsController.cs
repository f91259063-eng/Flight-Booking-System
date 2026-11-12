
using Flight_Booking_System.Models;
using Flight_Booking_System.Repositories;
using Flight_Booking_System.ModelsServices;
using Flight_Booking_System.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Flight_Booking_System.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SettingsController : Controller
    {
        private readonly IRepository<Setting> _settingRepository;
        private readonly IActivityLogService _activityLogService;

        public SettingsController(
            IRepository<Setting> settingRepository,
            IActivityLogService activityLogService)
        {
            _settingRepository = settingRepository;
            _activityLogService = activityLogService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var setting = await _settingRepository.GetOneAsync(
                filter: s => true,
                IsTracking: false);

            if (setting == null)
            {
                return View(new SettingsViewModel
                {
                    BookingCutoffHours = 24
                });
            }

            var model = new SettingsViewModel
            {
                PricePerKm = setting.PricePerKm,
                BookingCutoffHours = setting.BookingCutoffHours
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(SettingsViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var setting = await _settingRepository.GetOneAsync(
                filter: s => true,
                IsTracking: true);

            string oldValues;
            string newValues;

            if (setting == null)
            {
                setting = new Setting
                {
                    PricePerKm = model.PricePerKm,
                    BookingCutoffHours = model.BookingCutoffHours,
                    LastUpdated = DateTime.UtcNow
                };

                oldValues = "No previous settings";
                newValues =
                    $"PricePerKm: {model.PricePerKm}, " +
                    $"BookingCutoffHours: {model.BookingCutoffHours}";

                await _settingRepository.InsertAsync(setting);
            }
            else
            {
                oldValues =
                    $"PricePerKm: {setting.PricePerKm}, " +
                    $"BookingCutoffHours: {setting.BookingCutoffHours}";

                newValues =
                    $"PricePerKm: {model.PricePerKm}, " +
                    $"BookingCutoffHours: {model.BookingCutoffHours}";

                setting.PricePerKm = model.PricePerKm;
                setting.BookingCutoffHours = model.BookingCutoffHours;
                setting.LastUpdated = DateTime.UtcNow;

                _settingRepository.Update(setting);
            }

            await _settingRepository.CommitAsync();

            await _activityLogService.LogAsync(
                control: "Settings",
                action: "Update",
                entityName: "Setting",
                entityId: setting.Id.ToString(),
                description:
                    $"Settings changed by {User.Identity?.Name}. " +
                    $"Old values: [{oldValues}]. " +
                    $"New values: [{newValues}]");

            TempData["Success"] = "Settings saved successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}

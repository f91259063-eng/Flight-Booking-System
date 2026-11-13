
using Flight_Booking_System.Data;
using Flight_Booking_System.Models;
using Flight_Booking_System.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Flight_Booking_System.Areas.Customer.Controllers
{
    [Area("Customer")]
    [Authorize(Roles = "Customer")]
    public class NotificationsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public NotificationsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            // Get all notifications belonging to this Customer
            var notifications = await _context.Notifications
                .Where(n => n.RecipientUserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new
                {
                    n.Id,
                    n.Title,
                    n.Message,
                    n.CreatedAt,
                    IsRead = n.Reads.Any(r => r.UserId == userId)
                })
                .ToListAsync();

            // Find unread notifications
            var unreadNotificationIds = notifications
                .Where(n => !n.IsRead)
                .Select(n => n.Id)
                .ToList();

            // Mark all unread notifications as read
            if (unreadNotificationIds.Count > 0)
            {
                var now = DateTime.Now;

                var readRecords = unreadNotificationIds.Select(id =>
                    new NotificationRead
                    {
                        NotificationId = id,
                        UserId = userId,
                        ReadAt = now
                    });

                _context.NotificationReads.AddRange(readRecords);

                await _context.SaveChangesAsync();
            }

            // Display all notifications as read
            var result = notifications.Select(n => new
            {
                n.Id,
                n.Title,
                n.Message,
                n.CreatedAt,
                IsRead = true
            }).ToList();

            return View(result);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n =>
                    n.Id == id &&
                    n.RecipientUserId == userId);

            if (notification == null)
                return NotFound();

            bool alreadyRead = await _context.NotificationReads
                .AnyAsync(r =>
                    r.NotificationId == id &&
                    r.UserId == userId);

            if (!alreadyRead)
            {
                _context.NotificationReads.Add(new NotificationRead
                {
                    NotificationId = id,
                    UserId = userId,
                    ReadAt = DateTime.Now
                });

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}

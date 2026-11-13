
using Flight_Booking_System.Data;
using Flight_Booking_System.Models;
using Microsoft.EntityFrameworkCore;

namespace Flight_Booking_System.Services.Notifications
{
    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext _context;

        public NotificationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task NotifyPaymentResultAsync(
            Payment payment,
            Booking booking,
            bool succeeded)
        {
            string type = succeeded
                ? "PaymentSucceeded"
                : "PaymentFailed";

            string result = succeeded
                ? "completed successfully"
                : "failed";

            string title = succeeded
                ? "Payment Successful"
                : "Payment Failed";

            // Customer notification
            bool customerNotificationExists =
                await _context.Notifications.AnyAsync(n =>
                    n.Type == type &&
                    n.RelatedEntityId == payment.Id &&
                    n.RecipientUserId == booking.UserId);

            if (!customerNotificationExists)
            {
                _context.Notifications.Add(new Notification
                {
                    Title = title,
                    Message = $"Your payment for booking " +
                              $"{booking.BookingReference} has {result}. " +
                              $"Amount: {payment.Amount:N2}.",

                    Type = type,
                    RecipientUserId = booking.UserId,
                    RelatedEntityId = payment.Id,
                    CreatedAt = DateTime.Now
                });
            }

            // Admin notification
            bool adminNotificationExists =
                await _context.Notifications.AnyAsync(n =>
                    n.Type == type &&
                    n.RelatedEntityId == payment.Id &&
                    n.TargetRole == "Admin");

            if (!adminNotificationExists)
            {
                _context.Notifications.Add(new Notification
                {
                    Title = title,
                    Message = $"Payment for booking " +
                              $"{booking.BookingReference} has {result}. " +
                              $"Amount: {payment.Amount:N2}.",

                    Type = type,
                    TargetRole = "Admin",
                    RelatedEntityId = payment.Id,
                    CreatedAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
        }
    }
}

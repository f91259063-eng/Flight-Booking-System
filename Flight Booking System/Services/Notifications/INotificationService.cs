
using Flight_Booking_System.Models;

namespace Flight_Booking_System.Services.Notifications
{
    public interface INotificationService
    {
        Task NotifyPaymentResultAsync(
            Payment payment,
            Booking booking,
            bool succeeded);
    }
}

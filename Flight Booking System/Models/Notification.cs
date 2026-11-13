
namespace Flight_Booking_System.Models
{
    public class Notification
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        // PaymentSucceeded, PaymentFailed, BookingConfirmed, etc.
        public string Type { get; set; } = string.Empty;

        // Used for Admin payment notifications
        public string? TargetRole { get; set; }

        // Used for customer-specific notifications
        public string? RecipientUserId { get; set; }

        public int? RelatedEntityId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ICollection<NotificationRead> Reads { get; set; }
            = new List<NotificationRead>();
    }
}

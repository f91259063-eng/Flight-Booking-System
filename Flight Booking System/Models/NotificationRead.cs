
namespace Flight_Booking_System.Models
{
    public class NotificationRead
    {
        public int Id { get; set; }

        public int NotificationId { get; set; }

        public string UserId { get; set; } = string.Empty;

        public DateTime ReadAt { get; set; }

        public Notification Notification { get; set; } = null!;
    }
}

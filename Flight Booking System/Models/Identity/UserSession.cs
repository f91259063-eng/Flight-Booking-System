
using Flight_Booking_System.Models;

namespace Flight_Booking_System.Models.Identity
{
    public class UserSession
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser User { get; set; } = null!;

        public DateTime LoginAt { get; set; } = DateTime.Now;

        public DateTime? LogoutAt { get; set; }

        public bool IsActive { get; set; } = true;

        public string? IpAddress { get; set; }

        public string? UserAgent { get; set; }

        public string? DeviceName { get; set; }

        // One Session → Many Activity Logs
        public ICollection<ActivityLog> ActivityLogs { get; set; }
            = new List<ActivityLog>();
    }
}

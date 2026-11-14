
using System.Security.Claims;
using Flight_Booking_System.Models;
using Flight_Booking_System.Models.Identity;
using Flight_Booking_System.ModelsServices;
using Flight_Booking_System.Repositories;

namespace Flight_Booking_System.Services
{
    public class ActivityLogService : IActivityLogService
    {
        private readonly IRepository<ActivityLog> _repository;
        private readonly IRepository<UserSession> _sessionRepository;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ActivityLogService(
            IRepository<ActivityLog> repository,
            IRepository<UserSession> sessionRepository,
            IHttpContextAccessor httpContextAccessor)
        {
            _repository = repository;
            _sessionRepository = sessionRepository;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task LogAsync(
            string control,
            string action,
            string? entityName = null,
            string? entityId = null,
            string? description = null)
        {
            var httpContext = _httpContextAccessor.HttpContext;

            var userId = httpContext?.User?
                .FindFirstValue(ClaimTypes.NameIdentifier);

            var ipAddress = httpContext?
                .Connection
                .RemoteIpAddress?
                .ToString();

            int? sessionId = null;

            if (!string.IsNullOrEmpty(userId))
            {
                var activeSession = await _sessionRepository.GetOneAsync(
                    filter: s => s.UserId == userId && s.IsActive,
                    IsTracking: false);

                sessionId = activeSession?.Id;
            }

            var activityLog = new ActivityLog
            {
                UserId = userId,
                SessionId = sessionId,
                Control = control,
                Action = action,
                EntityName = entityName,
                EntityId = entityId,
                Description = description,
                IpAddress = ipAddress,
                CreatedAt = DateTime.Now
            };

            await _repository.InsertAsync(activityLog);
            await _repository.CommitAsync();
        }
    }
}

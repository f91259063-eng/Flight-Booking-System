
using System.Security.Claims;
using Flight_Booking_System.Models.Identity;
using Flight_Booking_System.ModelsServices;
using Flight_Booking_System.Repositories;

namespace Flight_Booking_System.Services.Session
{
    public class SessionService : ISessionService
    {
        private readonly IRepository<UserSession> _repository;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public SessionService(
            IRepository<UserSession> repository,
            IHttpContextAccessor httpContextAccessor)
        {
            _repository = repository;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task StartSessionAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return;

            var activeSessions = await _repository.GetAllAsync(
                filter: s => s.UserId == userId && s.IsActive);

            foreach (var session in activeSessions)
            {
                session.IsActive = false;
                session.LogoutAt = DateTime.Now;
                _repository.Update(session);
            }

            var httpContext = _httpContextAccessor.HttpContext;

            var ipAddress = httpContext?.Connection
                .RemoteIpAddress?.ToString();

            var userAgent = httpContext?.Request
                .Headers.UserAgent.ToString();

            var newSession = new UserSession
            {
                UserId = userId,
                LoginAt = DateTime.Now,
                IsActive = true,
                IpAddress = ipAddress,
                UserAgent = userAgent,
                DeviceName = string.IsNullOrWhiteSpace(userAgent)
                    ? "Unknown Device"
                    : userAgent
            };

            await _repository.InsertAsync(newSession);
            await _repository.CommitAsync();
        }

        public async Task EndSessionAsync()
        {
            var httpContext = _httpContextAccessor.HttpContext;

            var userId = httpContext?.User?
                .FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return;

            var activeSessions = await _repository.GetAllAsync(
                filter: s => s.UserId == userId && s.IsActive);

            foreach (var session in activeSessions)
            {
                session.IsActive = false;
                session.LogoutAt = DateTime.Now;
                _repository.Update(session);
            }

            await _repository.CommitAsync();
        }
    }
}

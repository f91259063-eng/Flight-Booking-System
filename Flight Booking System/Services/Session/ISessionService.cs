
namespace Flight_Booking_System.ModelsServices
{
    public interface ISessionService
    {
        Task StartSessionAsync(string userId);

        Task EndSessionAsync();
    }
}

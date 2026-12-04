using Microsoft.AspNetCore.SignalR;
using SmartBadminton.Application.Interfaces;
using SmartBadminton.Web.Hubs;

namespace SmartBadminton.Web.Services;

public class SignalRRealtimeNotifier : IRealtimeNotifier
{
    private readonly IHubContext<CourtHub> _hubContext;

    public SignalRRealtimeNotifier(IHubContext<CourtHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task NotifyScheduleUpdatedAsync(DateOnly date, int bookingId, string eventType, string message)
    {
        return _hubContext.Clients.All.SendAsync("ScheduleUpdated", new
        {
            date = date.ToString("yyyy-MM-dd"),
            bookingId,
            eventType,
            message,
            timestamp = DateTime.UtcNow
        });
    }
}

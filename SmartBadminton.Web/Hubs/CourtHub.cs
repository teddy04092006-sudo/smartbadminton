using Microsoft.AspNetCore.SignalR;

namespace SmartBadminton.Web.Hubs;

public class CourtHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        await Clients.Caller.SendAsync("Connected", Context.ConnectionId);
        await base.OnConnectedAsync();
    }
}

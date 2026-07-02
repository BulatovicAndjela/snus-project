using Microsoft.AspNetCore.SignalR;

namespace NotificationService.Hubs
{
    public class AlarmHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            await Clients.Caller.SendAsync("Connected", "Alarm monitoring active.");
            await base.OnConnectedAsync();
        }
    }
}

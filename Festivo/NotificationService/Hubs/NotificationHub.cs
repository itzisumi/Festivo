using Microsoft.AspNetCore.SignalR;
using NotificationService.Controllers;

namespace NotificationService.Hubs;

public class NotificationHub : Hub
{
    public const string GroupName = "notifications";

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName);
        await base.OnConnectedAsync();
    }
}
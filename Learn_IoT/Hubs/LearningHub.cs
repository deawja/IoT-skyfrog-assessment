using Learn_IoT.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Learn_IoT.Hubs;

[Authorize]
public sealed class LearningHub : Hub
{
    internal const string Staff = "learning-staff";

    public override async Task OnConnectedAsync()
    {
        var user = Context.User!;
        if (user.IsInRole(nameof(UserRole.Ta)) || user.IsInRole(nameof(UserRole.Admin)))
            await Groups.AddToGroupAsync(Context.ConnectionId, Staff);
        await base.OnConnectedAsync();
    }
}

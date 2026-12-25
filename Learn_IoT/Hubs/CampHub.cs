using Learn_IoT.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Learn_IoT.Hubs;

[Authorize(Roles = nameof(UserRole.CampStudent) + "," + nameof(UserRole.Ta) + "," + nameof(UserRole.Admin))]
public sealed class CampHub : Hub
{
    internal const string Staff = "camp-staff";

    public override async Task OnConnectedAsync()
    {
        var user = Context.User!;
        if (user.IsInRole(nameof(UserRole.Ta)) || user.IsInRole(nameof(UserRole.Admin)))
            await Groups.AddToGroupAsync(Context.ConnectionId, Staff);
        await base.OnConnectedAsync();
    }
}

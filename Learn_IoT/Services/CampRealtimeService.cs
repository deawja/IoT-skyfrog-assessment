using Learn_IoT.Data;
using Learn_IoT.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Learn_IoT.Services;

public sealed class CampRealtimeService(IHubContext<CampHub> hub, ApplicationDbContext db,
    ILogger<CampRealtimeService> logger)
{
    // SignalR /api/camp/hub — reload data through authorized GET routes.
    // Seats are shared across sessions in the same room.
    public Task Layout() => Publish(() => hub.Clients.All.SendAsync("LayoutChanged"));
    public Task Session(long id) => Publish(() => hub.Clients.All.SendAsync("SessionChanged", id));
    public Task Rounds(long id) => Publish(() => hub.Clients.All.SendAsync("RoundsChanged", id));
    public Task FollowUps(long id) => Publish(() =>
        hub.Clients.Group(CampHub.Staff).SendAsync("FollowUpsChanged", id));

    public Task Help(long sessionId, long requestId, bool statusChanged = true) => Publish(async () =>
    {
        await hub.Clients.Group(CampHub.Staff).SendAsync("HelpQueueChanged", sessionId);
        var student = await db.HelpRequests
            .Where(r => r.Id == requestId && r.SessionId == sessionId &&
                (statusChanged || r.ReportedById == r.StudentId || r.StudentReason != null))
            .Select(r => (long?)r.StudentId).SingleOrDefaultAsync();
        if (student.HasValue)
            await hub.Clients.User(student.Value.ToString()).SendAsync("MyHelpChanged", sessionId);
    });

    private async Task Publish(Func<Task> send)
    {
        // The write has committed. A delivery failure must not trigger a retry.
        try { await send(); }
        catch (Exception ex) { logger.LogWarning(ex, "Camp notification failed after commit"); }
    }
}

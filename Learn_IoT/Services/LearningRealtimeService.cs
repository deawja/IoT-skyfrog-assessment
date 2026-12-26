using Learn_IoT.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace Learn_IoT.Services;

public sealed class LearningRealtimeService(IHubContext<LearningHub> hub, ILogger<LearningRealtimeService> logger)
{
    public Task Questions(long studentId) => Notify("QuestionsChanged", studentId);
    public Task Submissions(long studentId) => Notify("SubmissionsChanged", studentId);

    private async Task Notify(string name, long studentId)
    {
        try
        {
            // Send only invalidations. The GET endpoints check access on each reload.
            await Task.WhenAll(hub.Clients.Group(LearningHub.Staff).SendAsync(name),
                hub.Clients.User(studentId.ToString()).SendAsync(name));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Notification {Event} failed after commit", name);
        }
    }
}

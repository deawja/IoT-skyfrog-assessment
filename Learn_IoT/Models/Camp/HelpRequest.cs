namespace Learn_IoT.Models;

internal class HelpRequest
{
    public long Id { get; set; }
    public long SessionId { get; set; }
    public long StudentId { get; set; }
    public long ReportedById { get; set; }
    public HelpReason Reason { get; set; }
    public string? Details { get; set; }
    // A student can join an existing staff report without exposing the private observation.
    public HelpReason? StudentReason { get; set; }
    public string? StudentDetails { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public long? AssignedTaId { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public HelpStatus Status => (ClosedAt, AssignedTaId) switch
    {
        (not null, _) => HelpStatus.Closed,
        (_, not null) => HelpStatus.InProgress,
        _ => HelpStatus.Waiting
    };
}

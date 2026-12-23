namespace Learn_IoT.Models;

// Staff only. A follow-up can remain active after an immediate request is closed.
internal class StudentFollowUp
{
    public long Id { get; set; }
    public long SessionId { get; set; }
    public long StudentId { get; set; }
    public long RecordedById { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
}

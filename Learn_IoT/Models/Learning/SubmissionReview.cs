namespace Learn_IoT.Models;

public class SubmissionReview
{
    public long SubmissionId { get; set; }
    public long ReviewerId { get; set; }
    public bool? Passed { get; set; }
    public required string Feedback { get; set; }
    public DateTimeOffset ReviewedAt { get; set; }
}

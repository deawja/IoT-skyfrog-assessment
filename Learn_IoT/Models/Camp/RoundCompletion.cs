namespace Learn_IoT.Models;

public class RoundCompletion
{
    public long RoundId { get; set; }
    public long StudentId { get; set; }
    public DateTimeOffset CompletedAt { get; set; }
}

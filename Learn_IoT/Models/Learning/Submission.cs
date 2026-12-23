namespace Learn_IoT.Models;

public class Submission
{
    public long Id { get; set; }
    public long ExerciseId { get; set; }
    public long StudentId { get; set; }
    public required string Answer { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }
}

namespace Learn_IoT.Models;

public class LessonProgress
{
    public long StudentId { get; set; }
    public long LessonId { get; set; }
    public DateTimeOffset LastViewedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}

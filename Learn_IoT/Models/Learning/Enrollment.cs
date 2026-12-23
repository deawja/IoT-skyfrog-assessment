namespace Learn_IoT.Models;

public class Enrollment
{
    public long CourseId { get; set; }
    public long StudentId { get; set; }
    public DateTimeOffset JoinedAt { get; set; }
}

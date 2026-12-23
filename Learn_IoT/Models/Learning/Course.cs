namespace Learn_IoT.Models;

public class Course
{
    public long Id { get; set; }
    public required string Title { get; set; }
    public bool IsPublished { get; set; }

    public ICollection<Lesson> Lessons { get; } = new List<Lesson>();
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<Enrollment> Enrollments { get; } = new List<Enrollment>();
}

namespace Learn_IoT.Models;

public class Course
{
    public long Id { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public bool IsPublished { get; set; }
    public bool IsDraft { get; set; }
    public string? CoverType { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public byte[]? Cover { get; set; }

    public ICollection<Lesson> Lessons { get; } = new List<Lesson>();
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<Enrollment> Enrollments { get; } = new List<Enrollment>();
}

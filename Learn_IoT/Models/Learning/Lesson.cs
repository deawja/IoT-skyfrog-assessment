namespace Learn_IoT.Models;

public class Lesson
{
    public long Id { get; set; }
    public bool IsDeleted { get; set; }
    public string? YoutubeUrl { get; set; }
    public long CourseId { get; set; }
    public int Position { get; set; }
    public required string Title { get; set; }
    public required string Content { get; set; }

    public ICollection<Exercise> Exercises { get; } = new List<Exercise>();
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<LessonQuestion> Questions { get; } = new List<LessonQuestion>();
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<LessonProgress> ProgressEntries { get; } = new List<LessonProgress>();
}

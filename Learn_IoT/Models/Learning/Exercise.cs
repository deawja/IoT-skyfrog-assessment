namespace Learn_IoT.Models;

public class Exercise
{
    public long Id { get; set; }
    public bool IsDeleted { get; set; }
    public string? YoutubeUrl { get; set; }
    public long LessonId { get; set; }
    public int Position { get; set; }
    public required string Prompt { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<Submission> Submissions { get; } = new List<Submission>();
}

namespace Learn_IoT.Models;

public class UserAccount
{
    public long Id { get; set; }
    public required string DisplayName { get; set; }
    public required string Email { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string PasswordHash { get; set; } = null!;
    public UserRole Role { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<Enrollment> Enrollments { get; } = new List<Enrollment>();
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<LessonProgress> LessonProgressEntries { get; } = new List<LessonProgress>();
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<Submission> Submissions { get; } = new List<Submission>();
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<LessonQuestion> Questions { get; } = new List<LessonQuestion>();
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<CampParticipant> CampParticipations { get; } = new List<CampParticipant>();
}

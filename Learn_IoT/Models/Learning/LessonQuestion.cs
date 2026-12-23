namespace Learn_IoT.Models;

public class LessonQuestion
{
    public long Id { get; set; }
    public long LessonId { get; set; }
    public long StudentId { get; set; }
    public required string Body { get; set; }
    public DateTimeOffset AskedAt { get; set; }

    public ICollection<QuestionReply> Replies { get; } = new List<QuestionReply>();
}

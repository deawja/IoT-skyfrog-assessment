namespace Learn_IoT.Models;

public class QuestionReply
{
    public long Id { get; set; }
    public long QuestionId { get; set; }
    public long AuthorId { get; set; }
    public required string Body { get; set; }
    public DateTimeOffset SentAt { get; set; }
}

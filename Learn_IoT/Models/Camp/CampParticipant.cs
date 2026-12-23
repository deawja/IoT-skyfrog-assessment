namespace Learn_IoT.Models;

public class CampParticipant
{
    public long SessionId { get; set; }
    public long StudentId { get; set; }

    internal ICollection<HelpRequest> HelpRequests { get; } = new List<HelpRequest>();
    internal ICollection<StudentFollowUp> FollowUps { get; } = new List<StudentFollowUp>();
}

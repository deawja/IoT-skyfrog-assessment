namespace Learn_IoT.Models;

public class CampSession
{
    public long Id { get; set; }
    public DateOnly? SessionDate { get; set; }
    public string? Title { get; set; }
    [System.ComponentModel.DataAnnotations.MaxLength(2048)]
    public string? SlidesUrl { get; set; }
    public CampSessionStatus Status { get; set; }
    public DateTimeOffset? OpenedAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public int DeskCount { get; set; }
    public long InstructorId { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<CampParticipant> Participants { get; } = new List<CampParticipant>();
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<SeatAssignment> SeatAssignments { get; } = new List<SeatAssignment>();
    public ICollection<ActivityRound> Rounds { get; } = new List<ActivityRound>();
}

namespace Learn_IoT.Models;

public class CampSession
{
    public long Id { get; set; }
    public required string RoomName { get; set; }
    public int DeskCount { get; set; }
    public long InstructorId { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<CampStaff> Staff { get; } = new List<CampStaff>();
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<CampParticipant> Participants { get; } = new List<CampParticipant>();
    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<SeatAssignment> SeatAssignments { get; } = new List<SeatAssignment>();
    public ICollection<ActivityRound> Rounds { get; } = new List<ActivityRound>();
}

namespace Learn_IoT.Models;

public class ActivityRound
{
    public long Id { get; set; }
    public long SessionId { get; set; }
    public int RoundNumber { get; set; }
    public required string Title { get; set; }
    [System.ComponentModel.DataAnnotations.MaxLength(2048)]
    public string? SourceCodeUrl { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public ICollection<RoundCompletion> Completions { get; } = new List<RoundCompletion>();
}

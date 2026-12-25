using System.ComponentModel.DataAnnotations;

namespace Learn_IoT.Contracts;

public record CreateLesson([Required] string Title, [Range(1, int.MaxValue)] int Position,
    [Required, RegularExpression(VideoUrl.Pattern)] string YoutubeUrl, string? Content);

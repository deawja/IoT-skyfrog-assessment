using System.ComponentModel.DataAnnotations;

namespace Learn_IoT.Contracts;

public record CreateExercise([Required] string Prompt, [Range(1, int.MaxValue)] int Position,
    [RegularExpression(VideoUrl.Pattern)] string? YoutubeUrl);

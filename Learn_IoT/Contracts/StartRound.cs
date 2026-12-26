using System.ComponentModel.DataAnnotations;

namespace Learn_IoT.Contracts;

public record StartRound([Required, StringLength(300)] string Title, [MaterialUrl] string? SourceCodeUrl = null);

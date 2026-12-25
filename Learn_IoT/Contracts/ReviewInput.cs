using System.ComponentModel.DataAnnotations;

namespace Learn_IoT.Contracts;

public record ReviewInput([Required] bool? Passed, string? Feedback);

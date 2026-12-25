using System.ComponentModel.DataAnnotations;

namespace Learn_IoT.Contracts;

public record CreateCourse([Required] string Title, string? Description);

using System.ComponentModel.DataAnnotations;

namespace Learn_IoT.Contracts;

public record CampLayout(
    [Range(1, 1000)] int DeskCount,
    [Range(1, long.MaxValue)] long InstructorId);

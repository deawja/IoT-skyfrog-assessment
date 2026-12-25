using System.ComponentModel.DataAnnotations;

namespace Learn_IoT.Contracts;

public record StaffNote([StringLength(2000)] string? Note);

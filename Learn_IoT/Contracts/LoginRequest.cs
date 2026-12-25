using System.ComponentModel.DataAnnotations;

namespace Learn_IoT.Contracts;

public record LoginRequest(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128)] string Password);

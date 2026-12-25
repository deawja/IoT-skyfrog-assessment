using System.ComponentModel.DataAnnotations;

namespace Learn_IoT.Contracts;

public record SignupRequest(
    [Required, StringLength(100)] string DisplayName,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128, MinimumLength = 12)] string Password);

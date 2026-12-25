using System.ComponentModel.DataAnnotations;

namespace Learn_IoT.Contracts;

public class SubmitAnswer
{
    [Required]
    public required string Answer { get; set; }
    [Required]
    public required IFormFile Media { get; set; }
}

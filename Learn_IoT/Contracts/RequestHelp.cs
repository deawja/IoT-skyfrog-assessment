using System.ComponentModel.DataAnnotations;
using Learn_IoT.Models;

namespace Learn_IoT.Contracts;

public record RequestHelp([Required] HelpReason? Reason, [StringLength(2000)] string? Details);

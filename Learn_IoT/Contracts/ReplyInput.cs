using System.ComponentModel.DataAnnotations;

namespace Learn_IoT.Contracts;

public record ReplyInput([Required] string Body);

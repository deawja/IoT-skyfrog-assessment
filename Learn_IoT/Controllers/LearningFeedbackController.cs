using Learn_IoT.Contracts;
using Learn_IoT.Models;
using Learn_IoT.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Learn_IoT.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class LearningFeedbackController(LearningFeedbackService service) : ApiControllerBase
{
    private const string Staff = nameof(UserRole.Ta) + "," + nameof(UserRole.Admin);

    [HttpGet("submissions")]
    public async Task<IActionResult> Submissions([FromQuery] long? exerciseId) =>
        Respond(await service.Submissions(exerciseId));

    [HttpGet("submissions/{submissionId:long}/media")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Media(long submissionId, CancellationToken token) =>
        Respond(await service.Media(submissionId, token));

    [HttpGet("questions")]
    public async Task<IActionResult> Questions([FromQuery] long? lessonId) =>
        Respond(await service.Questions(lessonId));

    [Authorize(Roles = Staff)]
    [HttpPost("submissions/{submissionId:long}/review")]
    public async Task<IActionResult> Review(long submissionId, ReviewInput input) =>
        Respond(await service.Review(submissionId, input));

    [Authorize(Roles = Staff)]
    [HttpPost("questions/{questionId:long}/replies")]
    public async Task<IActionResult> Reply(long questionId, ReplyInput input) =>
        Respond(await service.Reply(questionId, input));
}

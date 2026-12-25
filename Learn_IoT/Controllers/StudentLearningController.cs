using Learn_IoT.Contracts;
using Learn_IoT.Models;
using Learn_IoT.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Learn_IoT.Controllers;

[ApiController]
[Route("api")]
[Authorize(Roles = nameof(UserRole.Student) + "," + nameof(UserRole.CampStudent))]
public class StudentLearningController(StudentLearningService service) : ApiControllerBase
{
    [HttpPost("courses/{courseId:long}/enroll")]
    public async Task<IActionResult> Enroll(long courseId) =>
        Respond(await service.Enroll(courseId));

    [HttpGet("me/courses")]
    public async Task<IActionResult> Progress() =>
        Respond(await service.Progress());

    [HttpPut("lessons/{lessonId:long}/watched")]
    public async Task<IActionResult> MarkWatched(long lessonId) =>
        Respond(await service.MarkWatched(lessonId));

    [HttpPost("exercises/{exerciseId:long}/submissions")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(27 * 1024 * 1024)]
    public async Task<IActionResult> Submit(long exerciseId, [FromForm] SubmitAnswer input, CancellationToken token) =>
        Respond(await service.Submit(exerciseId, input, token, Request.Form.Files.Count));

    [HttpPost("lessons/{lessonId:long}/questions")]
    public async Task<IActionResult> Ask(long lessonId, AskQuestion input) =>
        Respond(await service.Ask(lessonId, input));
}

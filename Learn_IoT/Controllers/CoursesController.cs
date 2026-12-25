using Learn_IoT.Contracts;
using Learn_IoT.Models;
using Learn_IoT.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Learn_IoT.Controllers;

[ApiController]
[Route("api")]
public class CoursesController(CoursesService service) : ApiControllerBase
{
    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("courses/{courseId:long}/publish")]
    public async Task<IActionResult> Publish(long courseId) =>
        Respond(await service.Publish(courseId));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("courses/{courseId:long}/draft")]
    public async Task<IActionResult> Draft(long courseId) =>
        Respond(await service.Draft(courseId));

    [HttpGet("courses")]
    public async Task<IActionResult> Courses([FromQuery] string? search) =>
        Respond(await service.Courses(search));

    [HttpGet("courses/{courseId:long}/cover")]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> Cover(long courseId) =>
        Respond(await service.Cover(courseId));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("courses/{courseId:long}/cover")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadCover(long courseId, IFormFile cover, CancellationToken token) =>
        Respond(await service.UploadCover(courseId, cover, token, Request.Form.Files.Count));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("courses/{courseId:long}")]
    public async Task<IActionResult> UpdateCourse(long courseId, CreateCourse input) =>
        Respond(await service.UpdateCourse(courseId, input));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpDelete("courses/{courseId:long}")]
    public async Task<IActionResult> DeleteCourse(long courseId) =>
        Respond(await service.DeleteCourse(courseId));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("lessons/{lessonId:long}")]
    public async Task<IActionResult> UpdateLesson(long lessonId, CreateLesson input) =>
        Respond(await service.UpdateLesson(lessonId, input));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpDelete("lessons/{lessonId:long}")]
    public async Task<IActionResult> DeleteLesson(long lessonId) =>
        Respond(await service.DeleteLesson(lessonId));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpDelete("exercises/{exerciseId:long}")]
    public async Task<IActionResult> DeleteExercise(long exerciseId) =>
        Respond(await service.DeleteExercise(exerciseId));

    [HttpGet("courses/{courseId:long}/lessons")]
    public async Task<IActionResult> Lessons(long courseId) =>
        Respond(await service.Lessons(courseId));

    [HttpGet("lessons/{lessonId:long}/exercises")]
    public async Task<IActionResult> Exercises(long lessonId) =>
        Respond(await service.Exercises(lessonId));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("courses")]
    public async Task<IActionResult> AddCourse(CreateCourse input) =>
        Respond(await service.AddCourse(input));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("courses/{courseId:long}/lessons")]
    public async Task<IActionResult> AddLesson(long courseId, CreateLesson input) =>
        Respond(await service.AddLesson(courseId, input));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("lessons/{lessonId:long}/exercises")]
    public async Task<IActionResult> AddExercise(long lessonId, CreateExercise input) =>
        Respond(await service.AddExercise(lessonId, input));
}

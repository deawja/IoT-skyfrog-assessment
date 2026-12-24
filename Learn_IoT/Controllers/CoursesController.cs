using System.ComponentModel.DataAnnotations;
using Learn_IoT.Data;
using Learn_IoT.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Learn_IoT.Controllers;

[ApiController]
[Route("api")]
public class CoursesController(ApplicationDbContext db) : ControllerBase
{
    private const string Video = @"^https://(?:(?:www\.|m\.)?youtube\.com/(?:watch\?v=|shorts/|embed/|live/)|youtu\.be/)[a-zA-Z0-9_-]{11}(?:[?&#][^\s]*)?$";

    public record CreateCourse([Required] string Title);
    public record CreateLesson([Required] string Title, [Range(1, int.MaxValue)] int Position,
        [Required, RegularExpression(Video)] string YoutubeUrl, string? Content);
    public record CreateExercise([Required] string Prompt, [Range(1, int.MaxValue)] int Position,
        [RegularExpression(Video)] string? YoutubeUrl);

    [HttpGet("courses")]
    public async Task<IActionResult> Courses([FromQuery] string? search)
    {
        var courses = db.Courses.Where(c => c.IsPublished);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();
            courses = courses.Where(c => c.Title.Contains(keyword));
        }

        return Ok(await courses.OrderBy(c => c.Id)
            .Select(c => new
            {
                c.Id, c.Title,
                coverUrl = c.CoverType == null ? null : "/api/courses/" + c.Id + "/cover"
            }).ToListAsync());
    }

    [HttpGet("courses/{courseId:long}/cover")]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> Cover(long courseId)
    {
        var image = await db.Courses.Where(c => c.Id == courseId && c.IsPublished)
            .Select(c => new { c.Cover, c.CoverType }).SingleOrDefaultAsync();
        if (image?.Cover is null || image.CoverType is null)
            return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(image.Cover, image.CoverType);
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("courses/{courseId:long}/cover")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadCover(long courseId, IFormFile cover, CancellationToken token)
    {
        if (Request.Form.Files.Count != 1 || cover.Length is 0 or > 5 * 1024 * 1024)
            return BadRequest(new { message = "ส่งรูปปกหนึ่งรูป ขนาดไม่เกิน 5 MiB" });
        var bytes = new byte[(int)cover.Length];
        await using var stream = cover.OpenReadStream();
        await stream.ReadExactlyAsync(bytes, token);
        var type = UploadMedia.DetectMediaType(bytes);
        if (type is not ("image/jpeg" or "image/png" or "image/webp"))
            return BadRequest(new { message = "รองรับรูป JPEG, PNG หรือ WebP" });
        var updated = await db.Courses.Where(c => c.Id == courseId && c.IsPublished)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Cover, bytes)
                .SetProperty(c => c.CoverType, type), token);
        return updated == 0 ? NotFound() : Ok(new { coverUrl = $"/api/courses/{courseId}/cover" });
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("courses/{courseId:long}")]
    public async Task<IActionResult> UpdateCourse(long courseId, CreateCourse input)
    {
        var updated = await db.Courses.Where(c => c.Id == courseId && c.IsPublished)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Title, input.Title.Trim()));
        return updated == 0 ? NotFound() : NoContent();
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpDelete("courses/{courseId:long}")]
    public async Task<IActionResult> DeleteCourse(long courseId)
    {
        var updated = await db.Courses.Where(c => c.Id == courseId && c.IsPublished)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.IsPublished, false));
        return updated == 0 ? NotFound() : NoContent();
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("lessons/{lessonId:long}")]
    public async Task<IActionResult> UpdateLesson(long lessonId, CreateLesson input)
    {
        try
        {
            var updated = await db.Lessons.Where(l => l.Id == lessonId &&
                    db.Courses.Any(c => c.Id == l.CourseId && c.IsPublished))
                .ExecuteUpdateAsync(set => set.SetProperty(l => l.Title, input.Title.Trim())
                    .SetProperty(l => l.Position, input.Position)
                    .SetProperty(l => l.YoutubeUrl, input.YoutubeUrl)
                    .SetProperty(l => l.Content, input.Content ?? ""));
            return updated == 0 ? NotFound() : NoContent();
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return Conflict(new { message = "ลำดับบทเรียนนี้ถูกใช้แล้ว" });
        }
    }

    [HttpGet("courses/{courseId:long}/lessons")]
    public async Task<IActionResult> Lessons(long courseId)
    {
        if (!await db.Courses.AnyAsync(c => c.Id == courseId && c.IsPublished))
            return NotFound();
        return Ok(await db.Lessons.Where(l => l.CourseId == courseId).OrderBy(l => l.Position)
            .Select(l => new { l.Id, l.Title, l.Position, l.YoutubeUrl, l.Content }).ToListAsync());
    }

    [HttpGet("lessons/{lessonId:long}/exercises")]
    public async Task<IActionResult> Exercises(long lessonId)
    {
        if (!await db.Courses.AnyAsync(c => c.IsPublished && c.Lessons.Any(l => l.Id == lessonId)))
            return NotFound();
        return Ok(await db.Exercises.Where(e => e.LessonId == lessonId).OrderBy(e => e.Position)
            .Select(e => new { e.Id, e.Position, e.Prompt, e.YoutubeUrl }).ToListAsync());
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("courses")]
    public async Task<IActionResult> AddCourse(CreateCourse input)
    {
        var course = new Course { Title = input.Title.Trim(), IsPublished = true };
        db.Courses.Add(course);
        await db.SaveChangesAsync();
        return StatusCode(201, new { course.Id, course.Title });
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("courses/{courseId:long}/lessons")]
    public async Task<IActionResult> AddLesson(long courseId, CreateLesson input)
    {
        if (!await db.Courses.AnyAsync(c => c.Id == courseId && c.IsPublished))
            return NotFound();
        var lesson = new Lesson
        {
            CourseId = courseId, Title = input.Title.Trim(), Position = input.Position,
            YoutubeUrl = input.YoutubeUrl, Content = input.Content ?? ""
        };
        db.Lessons.Add(lesson);
        return await SavePosition(() => lesson.Id);
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("lessons/{lessonId:long}/exercises")]
    public async Task<IActionResult> AddExercise(long lessonId, CreateExercise input)
    {
        if (!await db.Courses.AnyAsync(c => c.IsPublished && c.Lessons.Any(l => l.Id == lessonId)))
            return NotFound();
        var exercise = new Exercise
        {
            LessonId = lessonId, Position = input.Position, Prompt = input.Prompt, YoutubeUrl = input.YoutubeUrl
        };
        db.Exercises.Add(exercise);
        return await SavePosition(() => exercise.Id);
    }

    private async Task<IActionResult> SavePosition(Func<long> getId)
    {
        try
        {
            await db.SaveChangesAsync();
            return StatusCode(201, new { id = getId() });
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { message = "ลำดับนี้ถูกใช้แล้ว" });
        }
    }
}

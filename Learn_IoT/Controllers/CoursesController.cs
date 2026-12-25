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

    public record CreateCourse([Required] string Title, string? Description);
    public record CreateLesson([Required] string Title, [Range(1, int.MaxValue)] int Position,
        [Required, RegularExpression(Video)] string YoutubeUrl, string? Content);
    public record CreateExercise([Required] string Prompt, [Range(1, int.MaxValue)] int Position,
        [RegularExpression(Video)] string? YoutubeUrl);

    private IQueryable<Course> VisibleCourses => User.IsInRole(nameof(UserRole.Admin))
        ? db.Courses.Where(c => c.IsPublished || c.IsDraft)
        : db.Courses.Where(c => c.IsPublished);

    private async Task<bool> IsOrdered(long courseId)
    {
        var positions = await db.Lessons.Where(l => l.CourseId == courseId)
            .OrderBy(l => l.Position).Select(l => l.Position).ToListAsync();
        return positions.Count > 0 && positions.SequenceEqual(Enumerable.Range(1, positions.Count));
    }

    private IActionResult InvalidOrder() =>
        Conflict(new { message = "ต้องมีอย่างน้อย 1 บท และลำดับต้องเริ่มจาก 1 ต่อเนื่องกัน หากต้องการจัดลำดับใหม่ให้กลับเป็นฉบับร่าง" });

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("courses/{courseId:long}/publish")]
    public async Task<IActionResult> Publish(long courseId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (!await VisibleCourses.AnyAsync(c => c.Id == courseId))
            return NotFound();
        if (!await IsOrdered(courseId))
            return InvalidOrder();
        await db.Courses.Where(c => c.Id == courseId).ExecuteUpdateAsync(set => set
            .SetProperty(c => c.IsPublished, true).SetProperty(c => c.IsDraft, false));
        await transaction.CommitAsync();
        return NoContent();
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("courses/{courseId:long}/draft")]
    public async Task<IActionResult> Draft(long courseId)
    {
        var updated = await VisibleCourses.Where(c => c.Id == courseId).ExecuteUpdateAsync(set => set
            .SetProperty(c => c.IsPublished, false).SetProperty(c => c.IsDraft, true));
        return updated == 0 ? NotFound() : NoContent();
    }

    [HttpGet("courses")]
    public async Task<IActionResult> Courses([FromQuery] string? search)
    {
        var courses = VisibleCourses;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();
            courses = courses.Where(c => c.Title.Contains(keyword));
        }

        return Ok(await courses.OrderBy(c => c.Id)
            .Select(c => new
            {
                c.Id, c.Title, c.Description, c.IsPublished,
                coverUrl = c.CoverType == null ? null : "/api/courses/" + c.Id + "/cover"
            }).ToListAsync());
    }

    [HttpGet("courses/{courseId:long}/cover")]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> Cover(long courseId)
    {
        var image = await VisibleCourses.Where(c => c.Id == courseId)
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
        var updated = await VisibleCourses.Where(c => c.Id == courseId)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Cover, bytes)
                .SetProperty(c => c.CoverType, type), token);
        return updated == 0 ? NotFound() : Ok(new { coverUrl = $"/api/courses/{courseId}/cover" });
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("courses/{courseId:long}")]
    public async Task<IActionResult> UpdateCourse(long courseId, CreateCourse input)
    {
        var description = input.Description?.Trim();
        var updated = await VisibleCourses.Where(c => c.Id == courseId)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Title, input.Title.Trim())
                .SetProperty(c => c.Description, c => description ?? c.Description));
        return updated == 0 ? NotFound() : NoContent();
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpDelete("courses/{courseId:long}")]
    public async Task<IActionResult> DeleteCourse(long courseId)
    {
        var updated = await VisibleCourses.Where(c => c.Id == courseId)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.IsPublished, false).SetProperty(c => c.IsDraft, false));
        return updated == 0 ? NotFound() : NoContent();
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("lessons/{lessonId:long}")]
    public async Task<IActionResult> UpdateLesson(long lessonId, CreateLesson input)
    {
        return await ChangeLesson(lessonId, input);
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpDelete("lessons/{lessonId:long}")]
    public Task<IActionResult> DeleteLesson(long lessonId) => ChangeLesson(lessonId, null);

    private async Task<IActionResult> ChangeLesson(long lessonId, CreateLesson? input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var lesson = await db.Lessons.SingleOrDefaultAsync(l => l.Id == lessonId);
        if (lesson is null)
            return NotFound();
        var course = await VisibleCourses.Where(c => c.Id == lesson.CourseId)
            .Select(c => new { c.IsPublished }).SingleOrDefaultAsync();
        if (course is null)
            return NotFound();
        if (input is null)
            lesson.IsDeleted = true;
        else
        {
            lesson.Title = input.Title.Trim();
            lesson.Position = input.Position;
            lesson.YoutubeUrl = input.YoutubeUrl;
            lesson.Content = input.Content ?? "";
        }
        var result = await SavePosition();
        if (result is ConflictObjectResult)
            return result;
        if (course.IsPublished && !await IsOrdered(lesson.CourseId))
            return InvalidOrder();
        await transaction.CommitAsync();
        return result;
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpDelete("exercises/{exerciseId:long}")]
    public async Task<IActionResult> DeleteExercise(long exerciseId)
    {
        var updated = await db.Exercises.Where(e => e.Id == exerciseId &&
                VisibleCourses.Any(c => c.Lessons.Any(l => l.Id == e.LessonId)))
            .ExecuteUpdateAsync(set => set.SetProperty(e => e.IsDeleted, true));
        return updated == 0 ? NotFound() : NoContent();
    }

    [HttpGet("courses/{courseId:long}/lessons")]
    public async Task<IActionResult> Lessons(long courseId)
    {
        if (!await VisibleCourses.AnyAsync(c => c.Id == courseId))
            return NotFound();
        return Ok(await db.Lessons.Where(l => l.CourseId == courseId).OrderBy(l => l.Position)
            .Select(l => new { l.Id, l.Title, l.Position, l.YoutubeUrl, l.Content }).ToListAsync());
    }

    [HttpGet("lessons/{lessonId:long}/exercises")]
    public async Task<IActionResult> Exercises(long lessonId)
    {
        if (!await VisibleCourses.AnyAsync(c => c.Lessons.Any(l => l.Id == lessonId)))
            return NotFound();
        return Ok(await db.Exercises.Where(e => e.LessonId == lessonId).OrderBy(e => e.Position)
            .Select(e => new { e.Id, e.Position, e.Prompt, e.YoutubeUrl }).ToListAsync());
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("courses")]
    public async Task<IActionResult> AddCourse(CreateCourse input)
    {
        var course = new Course { Title = input.Title.Trim(), Description = input.Description?.Trim(), IsDraft = true };
        db.Courses.Add(course);
        await db.SaveChangesAsync();
        return StatusCode(201, new { course.Id, course.Title, course.Description, course.IsPublished });
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("courses/{courseId:long}/lessons")]
    public async Task<IActionResult> AddLesson(long courseId, CreateLesson input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var course = await VisibleCourses.Where(c => c.Id == courseId)
            .Select(c => new { c.IsPublished }).SingleOrDefaultAsync();
        if (course is null)
            return NotFound();
        var lesson = new Lesson
        {
            CourseId = courseId, Title = input.Title.Trim(), Position = input.Position,
            YoutubeUrl = input.YoutubeUrl, Content = input.Content ?? ""
        };
        db.Lessons.Add(lesson);
        var result = await SavePosition(() => lesson.Id);
        if (result is ConflictObjectResult)
            return result;
        if (course.IsPublished && !await IsOrdered(courseId))
            return InvalidOrder();
        await transaction.CommitAsync();
        return result;
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost("lessons/{lessonId:long}/exercises")]
    public async Task<IActionResult> AddExercise(long lessonId, CreateExercise input)
    {
        if (!await VisibleCourses.AnyAsync(c => c.Lessons.Any(l => l.Id == lessonId)))
            return NotFound();
        var exercise = new Exercise
        {
            LessonId = lessonId, Position = input.Position, Prompt = input.Prompt, YoutubeUrl = input.YoutubeUrl
        };
        db.Exercises.Add(exercise);
        return await SavePosition(() => exercise.Id);
    }

    private async Task<IActionResult> SavePosition(Func<long>? getId = null)
    {
        try
        {
            await db.SaveChangesAsync();
            return getId is null ? NoContent() : StatusCode(201, new { id = getId() });
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { message = "ลำดับนี้ถูกใช้แล้ว" });
        }
    }
}

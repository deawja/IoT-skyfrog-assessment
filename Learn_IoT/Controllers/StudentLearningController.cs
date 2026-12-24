using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Learn_IoT.Data;
using Learn_IoT.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Learn_IoT.Controllers;

[ApiController]
[Route("api")]
[Authorize(Roles = nameof(UserRole.Student))]
public class StudentLearningController(ApplicationDbContext db) : ControllerBase
{
    private long StudentId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private IQueryable<Course> MyCourses => db.Courses
        .Where(c => c.IsPublished && c.Enrollments.Any(e => e.StudentId == StudentId));

    public class SubmitAnswer
    {
        [Required]
        public required string Answer { get; set; }
        [Required]
        public required IFormFile Media { get; set; }
    }
    public record AskQuestion([Required] string Body);

    [HttpPost("courses/{courseId:long}/enroll")]
    public async Task<IActionResult> Enroll(long courseId)
    {
        if (!await db.Courses.AnyAsync(c => c.Id == courseId && c.IsPublished))
            return NotFound();
        db.Enrollments.Add(new Enrollment
        {
            CourseId = courseId, StudentId = StudentId, JoinedAt = DateTimeOffset.UtcNow
        });
        return await SaveOnce();
    }

    [HttpGet("me/courses")]
    public async Task<IActionResult> Progress() =>
        Ok(await MyCourses.OrderBy(c => c.Id).Select(c => new
        {
            c.Id, c.Title,
            coverUrl = c.CoverType == null ? null : "/api/courses/" + c.Id + "/cover",
            lessons = c.Lessons.OrderBy(l => l.Position).Select(l => new
            {
                l.Id, l.Title, l.YoutubeUrl,
                watched = l.ProgressEntries.Any(p => p.StudentId == StudentId)
            })
        }).ToListAsync());

    [HttpPut("lessons/{lessonId:long}/watched")]
    public async Task<IActionResult> MarkWatched(long lessonId)
    {
        if (!await MyCourses.AnyAsync(c => c.Lessons.Any(l => l.Id == lessonId && l.YoutubeUrl != null)))
            return NotFound();
        db.LessonProgressEntries.Add(new LessonProgress { StudentId = StudentId, LessonId = lessonId });
        return await SaveOnce();
    }

    private async Task<IActionResult> SaveOnce()
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Concurrent requests for the same student and course or lesson are idempotent.
        }
        return NoContent();
    }

    [HttpPost("exercises/{exerciseId:long}/submissions")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(27 * 1024 * 1024)]
    public async Task<IActionResult> Submit(long exerciseId, [FromForm] SubmitAnswer input, CancellationToken token)
    {
        if (Request.Form.Files.Count != 1 || input.Media.Length is 0 or > 25 * 1024 * 1024)
            return BadRequest(new { message = "แนบไฟล์เดียว ขนาดไม่เกิน 25 MiB" });
        if (!await MyCourses.AnyAsync(c => c.Lessons.Any(l => l.Exercises.Any(e => e.Id == exerciseId))))
            return NotFound();
        var media = new byte[(int)input.Media.Length];
        await using var stream = input.Media.OpenReadStream();
        await stream.ReadExactlyAsync(media, token);
        var mediaType = UploadMedia.DetectMediaType(media);
        if (mediaType is null)
            return BadRequest(new { message = "รองรับรูป JPEG, PNG, WebP หรือวิดีโอ MP4" });
        var submission = new Submission
        {
            Media = media, MediaType = mediaType,
            StudentId = StudentId, ExerciseId = exerciseId, Answer = input.Answer,
            SubmittedAt = DateTimeOffset.UtcNow
        };
        db.Submissions.Add(submission);
        await db.SaveChangesAsync(token);
        return StatusCode(201, new { submission.Id, mediaUrl = $"/api/submissions/{submission.Id}/media" });
    }


    [HttpPost("lessons/{lessonId:long}/questions")]
    public async Task<IActionResult> Ask(long lessonId, AskQuestion input)
    {
        if (!await MyCourses.AnyAsync(c => c.Lessons.Any(l => l.Id == lessonId)))
            return NotFound();
        var question = new LessonQuestion
        {
            StudentId = StudentId, LessonId = lessonId, Body = input.Body, AskedAt = DateTimeOffset.UtcNow
        };
        db.LessonQuestions.Add(question);
        await db.SaveChangesAsync();
        return StatusCode(201, new { question.Id });
    }
}

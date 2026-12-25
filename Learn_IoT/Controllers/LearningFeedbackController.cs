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
[Authorize]
public class LearningFeedbackController(ApplicationDbContext db) : ControllerBase
{
    private const string Staff = nameof(UserRole.Ta) + "," + nameof(UserRole.Admin);
    private long UserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private bool IsStaff => User.IsInRole(nameof(UserRole.Ta)) || User.IsInRole(nameof(UserRole.Admin));

    public record ReviewInput([Required] bool? Passed, string? Feedback);
    public record ReplyInput([Required] string Body);

    [HttpGet("submissions")]
    public async Task<IActionResult> Submissions([FromQuery] long? exerciseId)
    {
        var query = db.Submissions.AsQueryable();
        if (!IsStaff)
            query = query.Where(s => s.StudentId == UserId);
        if (exerciseId.HasValue)
            query = query.Where(s => s.ExerciseId == exerciseId);
        return Ok(await query.OrderByDescending(s => s.SubmittedAt).Select(s => new
        {
            s.Id, s.StudentId, s.ExerciseId, s.AttemptNumber, s.Answer, s.SubmittedAt,
            studentName = db.UserAccounts.Where(u => u.Id == s.StudentId).Select(u => u.DisplayName).FirstOrDefault(),
            s.MediaType,
            mediaUrl = s.MediaType == null ? null : "/api/submissions/" + s.Id + "/media",
            review = db.SubmissionReviews.Where(r => r.SubmissionId == s.Id)
                .Select(r => new
                {
                    r.Passed, r.Feedback, r.ReviewerId, r.ReviewedAt,
                    reviewerName = db.UserAccounts.Where(u => u.Id == r.ReviewerId).Select(u => u.DisplayName).FirstOrDefault()
                }).SingleOrDefault()
        }).ToListAsync());
    }

    [HttpGet("submissions/{submissionId:long}/media")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Media(long submissionId, CancellationToken token)
    {
        var file = await db.Submissions
            .Where(s => s.Id == submissionId && (IsStaff || s.StudentId == UserId))
            .Select(s => new { s.Media, s.MediaType })
            .SingleOrDefaultAsync(token);
        if (file?.Media is null || file.MediaType is null)
            return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(file.Media, file.MediaType, enableRangeProcessing: true);
    }

    [HttpGet("questions")]
    public async Task<IActionResult> Questions([FromQuery] long? lessonId)
    {
        var query = db.LessonQuestions.AsQueryable();
        if (!IsStaff)
            query = query.Where(q => q.StudentId == UserId);
        if (lessonId.HasValue)
            query = query.Where(q => q.LessonId == lessonId);
        return Ok(await query.OrderByDescending(q => q.AskedAt).Select(q => new
        {
            q.Id, q.StudentId, q.LessonId, q.Body, q.AskedAt,
            studentName = db.UserAccounts.Where(u => u.Id == q.StudentId).Select(u => u.DisplayName).FirstOrDefault(),
            replies = q.Replies.OrderBy(r => r.SentAt).Select(r => new
            {
                r.Id, r.AuthorId, r.Body, r.SentAt,
                authorName = db.UserAccounts.Where(u => u.Id == r.AuthorId).Select(u => u.DisplayName).FirstOrDefault()
            })
        }).ToListAsync());
    }

    [Authorize(Roles = Staff)]
    [HttpPost("submissions/{submissionId:long}/review")]
    public async Task<IActionResult> Review(long submissionId, ReviewInput input)
    {
        if (!await db.Submissions.AnyAsync(s => s.Id == submissionId))
            return NotFound();
        db.SubmissionReviews.Add(new SubmissionReview
        {
            SubmissionId = submissionId, ReviewerId = UserId, ReviewedAt = DateTimeOffset.UtcNow,
            Passed = input.Passed, Feedback = input.Feedback ?? ""
        });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { message = "ตรวจคำตอบนี้แล้ว" });
        }
        return NoContent();
    }

    [Authorize(Roles = Staff)]
    [HttpPost("questions/{questionId:long}/replies")]
    public async Task<IActionResult> Reply(long questionId, ReplyInput input)
    {
        if (!await db.LessonQuestions.AnyAsync(q => q.Id == questionId))
            return NotFound();
        var reply = new QuestionReply
        {
            QuestionId = questionId, AuthorId = UserId, Body = input.Body, SentAt = DateTimeOffset.UtcNow
        };
        db.QuestionReplies.Add(reply);
        await db.SaveChangesAsync();
        return StatusCode(201, new { reply.Id });
    }
}

using Learn_IoT.Models;
using Learn_IoT.Contracts;
using Learn_IoT.Data;
using Microsoft.EntityFrameworkCore;
using static Learn_IoT.Services.ServiceResult;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

namespace Learn_IoT.Services;

public class LearningFeedbackService(ApplicationDbContext db, IHttpContextAccessor accessor, LearningRealtimeService realtime)
{
    private ClaimsPrincipal User => accessor.HttpContext!.User;

    private long UserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private bool IsStaff => User.IsInRole(nameof(UserRole.Ta)) || User.IsInRole(nameof(UserRole.Admin));

    public async Task<ServiceResult> Submissions(long? exerciseId)
    {
        var query = db.Submissions.AsQueryable();
        if (!IsStaff)
            query = query.Where(s => s.StudentId == UserId);
        if (exerciseId.HasValue)
            query = query.Where(s => s.ExerciseId == exerciseId);
        return Success(await query.OrderByDescending(s => s.SubmittedAt).Select(s => new
        {
            s.Id, s.StudentId, s.ExerciseId, s.AttemptNumber, s.Answer, s.SubmittedAt,
            lesson = (from e in db.Exercises join l in db.Lessons on e.LessonId equals l.Id
                      where e.Id == s.ExerciseId && db.Courses.Any(c => c.Id == l.CourseId && c.IsPublished)
                      select new { l.Id, l.CourseId, l.Title, e.Position }).FirstOrDefault(),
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

    public async Task<ServiceResult> Media(long submissionId, CancellationToken token)
    {
        var file = await db.Submissions
            .Where(s => s.Id == submissionId && (IsStaff || s.StudentId == UserId))
            .Select(s => new { s.Media, s.MediaType })
            .SingleOrDefaultAsync(token);
        if (file?.Media is null || file.MediaType is null)
            return Missing();
        return Download(file.Media, file.MediaType, enableRangeProcessing: true);
    }

    public async Task<ServiceResult> Questions(long? lessonId)
    {
        var query = db.LessonQuestions.AsQueryable();
        if (!IsStaff)
            query = query.Where(q => q.StudentId == UserId);
        if (lessonId.HasValue)
            query = query.Where(q => q.LessonId == lessonId);
        return Success(await query.OrderByDescending(q => q.AskedAt).Select(q => new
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

    public async Task<ServiceResult> Review(long submissionId, ReviewInput input)
    {
        var student = await db.Submissions.Where(s => s.Id == submissionId).Select(s => (long?)s.StudentId).SingleOrDefaultAsync();
        if (!student.HasValue)
            return Missing();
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
            return Conflict("ตรวจคำตอบนี้แล้ว");
        }
        await realtime.Submissions(student.Value);
        return Done();
    }

    public async Task<ServiceResult> Reply(long questionId, ReplyInput input)
    {
        var student = await db.LessonQuestions.Where(q => q.Id == questionId).Select(q => (long?)q.StudentId).SingleOrDefaultAsync();
        if (!student.HasValue)
            return Missing();
        var reply = new QuestionReply
        {
            QuestionId = questionId, AuthorId = UserId, Body = input.Body, SentAt = DateTimeOffset.UtcNow
        };
        db.QuestionReplies.Add(reply);
        await db.SaveChangesAsync();
        await realtime.Questions(student.Value);
        return Created(new { reply.Id });
    }
}

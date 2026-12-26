using Learn_IoT.Models;
using Learn_IoT.Contracts;
using Learn_IoT.Data;
using Microsoft.EntityFrameworkCore;
using static Learn_IoT.Services.ServiceResult;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

namespace Learn_IoT.Services;

public class StudentLearningService(ApplicationDbContext db, IHttpContextAccessor accessor, LearningRealtimeService realtime)
{
    private ClaimsPrincipal User => accessor.HttpContext!.User;

    private long StudentId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private IQueryable<Course> MyCourses => db.Courses
        .Where(c => c.IsPublished && c.Enrollments.Any(e => e.StudentId == StudentId));

    public async Task<ServiceResult> Enroll(long courseId)
    {
        if (!await db.Courses.AnyAsync(c => c.Id == courseId && c.IsPublished))
            return Missing();
        db.Enrollments.Add(new Enrollment
        {
            CourseId = courseId, StudentId = StudentId, JoinedAt = DateTimeOffset.UtcNow
        });
        return await SaveOnce();
    }

    public async Task<ServiceResult> Progress()
    {
        var courses = await MyCourses.OrderBy(c => c.Id).Select(c => new
        {
            c.Id, c.Title, c.Description,
            coverUrl = c.CoverType == null ? null : "/api/courses/" + c.Id + "/cover",
            lessons = c.Lessons.OrderBy(l => l.Position).Select(l => new
            {
                l.Id, l.Title, l.YoutubeUrl,
                watched = l.ProgressEntries.Any(p => p.StudentId == StudentId),
                exercises = l.Exercises.OrderBy(e => e.Position).Select(e => new
                {
                    e.Id,
                    latest = e.Submissions.Where(s => s.StudentId == StudentId)
                        .OrderByDescending(s => s.AttemptNumber)
                        .Select(s => new
                        {
                            s.Id, s.AttemptNumber,
                            passed = db.SubmissionReviews.Where(r => r.SubmissionId == s.Id)
                                .Select(r => r.Passed).FirstOrDefault()
                        }).FirstOrDefault()
                }).ToList()
            }).ToList()
        }).ToListAsync();

        return Success(courses.Select(c =>
        {
            var total = c.lessons.Count;
            var watched = c.lessons.Count(l => l.watched);
            return new
            {
                c.Id, c.Title, c.Description, c.coverUrl,
                totalLessons = total, watchedLessons = watched,
                progressPercent = total == 0 ? 0 : 100 * watched / total,
                lessons = c.lessons.Select(l => new
                {
                    l.Id, l.Title, l.YoutubeUrl, l.watched,
                    exercises = l.exercises.Select(e => new
                    {
                        e.Id, latestSubmissionId = e.latest?.Id,
                        attemptNumber = e.latest?.AttemptNumber ?? 0,
                        status = e.latest switch
                        {
                            null => ExerciseStatus.NotSubmitted,
                            { passed: true } => ExerciseStatus.Passed,
                            { passed: false } => ExerciseStatus.Failed,
                            _ => ExerciseStatus.Pending
                        }
                    })
                })
            };
        }));
    }

    public async Task<ServiceResult> MarkWatched(long lessonId)
    {
        if (!await MyCourses.AnyAsync(c => c.Lessons.Any(l => l.Id == lessonId && l.YoutubeUrl != null)))
            return Missing();
        db.LessonProgressEntries.Add(new LessonProgress { StudentId = StudentId, LessonId = lessonId });
        return await SaveOnce();
    }

    private async Task<ServiceResult> SaveOnce()
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Concurrent requests for the same student and course or lesson are idempotent.
        }
        return Done();
    }

    public async Task<ServiceResult> Submit(long exerciseId, SubmitAnswer input, CancellationToken token, int fileCount)
    {
        if (fileCount != 1 || input.Media.Length is 0 or > 25 * 1024 * 1024)
            return BadRequest("แนบไฟล์เดียว ขนาดไม่เกิน 25 MiB");
        if (!await MyCourses.AnyAsync(c => c.Lessons.Any(l => l.Exercises.Any(e => e.Id == exerciseId))))
            return Missing();
        var media = new byte[(int)input.Media.Length];
        await using var stream = input.Media.OpenReadStream();
        await stream.ReadExactlyAsync(media, token);
        var mediaType = UploadMedia.DetectMediaType(media);
        if (mediaType is null)
            return BadRequest("รองรับรูป JPEG, PNG, WebP หรือวิดีโอ MP4");
        var previousAttempt = await db.Submissions
            .Where(s => s.StudentId == StudentId && s.ExerciseId == exerciseId)
            .MaxAsync(s => (int?)s.AttemptNumber, token) ?? 0;
        var submission = new Submission
        {
            AttemptNumber = previousAttempt + 1,
            Media = media, MediaType = mediaType,
            StudentId = StudentId, ExerciseId = exerciseId, Answer = input.Answer,
            SubmittedAt = DateTimeOffset.UtcNow
        };
        db.Submissions.Add(submission);
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict("มีการส่งงานพร้อมกัน กรุณาตรวจสอบประวัติการส่งงาน");
        }
        await realtime.Submissions(StudentId);
        return Created(new
        {
            submission.Id, submission.AttemptNumber, status = ExerciseStatus.Pending,
            mediaUrl = $"/api/submissions/{submission.Id}/media"
        });
    }

    public async Task<ServiceResult> Ask(long lessonId, AskQuestion input)
    {
        if (!await MyCourses.AnyAsync(c => c.Lessons.Any(l => l.Id == lessonId)))
            return Missing();
        var question = new LessonQuestion
        {
            StudentId = StudentId, LessonId = lessonId, Body = input.Body, AskedAt = DateTimeOffset.UtcNow
        };
        db.LessonQuestions.Add(question);
        await db.SaveChangesAsync();
        await realtime.Questions(StudentId);
        return Created(new { question.Id });
    }
}

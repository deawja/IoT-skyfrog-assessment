using Learn_IoT.Models;
using Learn_IoT.Contracts;
using Learn_IoT.Data;
using Microsoft.EntityFrameworkCore;
using static Learn_IoT.Services.ServiceResult;
using Microsoft.Data.SqlClient;
using System.Security.Claims;

namespace Learn_IoT.Services;

public class CoursesService(ApplicationDbContext db, IHttpContextAccessor accessor)
{
    private ClaimsPrincipal User => accessor.HttpContext!.User;

    private IQueryable<Course> VisibleCourses => User.IsInRole(nameof(UserRole.Admin))
        ? db.Courses.Where(c => c.IsPublished || c.IsDraft)
        : db.Courses.Where(c => c.IsPublished);

    private async Task<bool> IsOrdered(long courseId)
    {
        var positions = await db.Lessons.Where(l => l.CourseId == courseId)
            .OrderBy(l => l.Position).Select(l => l.Position).ToListAsync();
        return positions.Count > 0 && positions.SequenceEqual(Enumerable.Range(1, positions.Count));
    }

    private ServiceResult InvalidOrder() =>
        Conflict("ต้องมีอย่างน้อย 1 บท และลำดับต้องเริ่มจาก 1 ต่อเนื่องกัน หากต้องการจัดลำดับใหม่ให้กลับเป็นฉบับร่าง");

    public async Task<ServiceResult> Publish(long courseId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (!await VisibleCourses.AnyAsync(c => c.Id == courseId))
            return Missing();
        if (!await IsOrdered(courseId))
            return InvalidOrder();
        await db.Courses.Where(c => c.Id == courseId).ExecuteUpdateAsync(set => set
            .SetProperty(c => c.IsPublished, true).SetProperty(c => c.IsDraft, false));
        await transaction.CommitAsync();
        return Done();
    }

    public async Task<ServiceResult> Draft(long courseId)
    {
        var updated = await VisibleCourses.Where(c => c.Id == courseId).ExecuteUpdateAsync(set => set
            .SetProperty(c => c.IsPublished, false).SetProperty(c => c.IsDraft, true));
        return updated == 0 ? Missing() : Done();
    }

    public async Task<ServiceResult> Courses(string? search)
    {
        var courses = VisibleCourses;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();
            courses = courses.Where(c => c.Title.Contains(keyword));
        }

        return Success(await courses.OrderBy(c => c.Id)
            .Select(c => new
            {
                c.Id, c.Title, c.Description, c.IsPublished,
                coverUrl = c.CoverType == null ? null : "/api/courses/" + c.Id + "/cover"
            }).ToListAsync());
    }

    public async Task<ServiceResult> Cover(long courseId)
    {
        var image = await VisibleCourses.Where(c => c.Id == courseId)
            .Select(c => new { c.Cover, c.CoverType }).SingleOrDefaultAsync();
        if (image?.Cover is null || image.CoverType is null)
            return Missing();
        return Download(image.Cover, image.CoverType);
    }

    public async Task<ServiceResult> UploadCover(long courseId, IFormFile cover, CancellationToken token, int fileCount)
    {
        if (fileCount != 1 || cover.Length is 0 or > 5 * 1024 * 1024)
            return BadRequest("ส่งรูปปกหนึ่งรูป ขนาดไม่เกิน 5 MiB");
        var bytes = new byte[(int)cover.Length];
        await using var stream = cover.OpenReadStream();
        await stream.ReadExactlyAsync(bytes, token);
        var type = UploadMedia.DetectMediaType(bytes);
        if (type is not ("image/jpeg" or "image/png" or "image/webp"))
            return BadRequest("รองรับรูป JPEG, PNG หรือ WebP");
        var updated = await VisibleCourses.Where(c => c.Id == courseId)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Cover, bytes)
                .SetProperty(c => c.CoverType, type), token);
        return updated == 0 ? Missing() : Success(new { coverUrl = $"/api/courses/{courseId}/cover" });
    }

    public async Task<ServiceResult> UpdateCourse(long courseId, CreateCourse input)
    {
        var description = input.Description?.Trim();
        var updated = await VisibleCourses.Where(c => c.Id == courseId)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Title, input.Title.Trim())
                .SetProperty(c => c.Description, c => description ?? c.Description));
        return updated == 0 ? Missing() : Done();
    }

    public async Task<ServiceResult> DeleteCourse(long courseId)
    {
        var updated = await VisibleCourses.Where(c => c.Id == courseId)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.IsPublished, false).SetProperty(c => c.IsDraft, false));
        return updated == 0 ? Missing() : Done();
    }

    public async Task<ServiceResult> UpdateLesson(long lessonId, CreateLesson input)
    {
        return await ChangeLesson(lessonId, input);
    }

    public Task<ServiceResult> DeleteLesson(long lessonId) => ChangeLesson(lessonId, null);

    private async Task<ServiceResult> ChangeLesson(long lessonId, CreateLesson? input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var lesson = await db.Lessons.SingleOrDefaultAsync(l => l.Id == lessonId);
        if (lesson is null)
            return Missing();
        var course = await VisibleCourses.Where(c => c.Id == lesson.CourseId)
            .Select(c => new { c.IsPublished }).SingleOrDefaultAsync();
        if (course is null)
            return Missing();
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
        if (result.Kind == ResultKind.Conflict)
            return result;
        if (course.IsPublished && !await IsOrdered(lesson.CourseId))
            return InvalidOrder();
        await transaction.CommitAsync();
        return result;
    }

    public async Task<ServiceResult> DeleteExercise(long exerciseId)
    {
        var updated = await db.Exercises.Where(e => e.Id == exerciseId &&
                VisibleCourses.Any(c => c.Lessons.Any(l => l.Id == e.LessonId)))
            .ExecuteUpdateAsync(set => set.SetProperty(e => e.IsDeleted, true));
        return updated == 0 ? Missing() : Done();
    }

    public async Task<ServiceResult> Lessons(long courseId)
    {
        if (!await VisibleCourses.AnyAsync(c => c.Id == courseId))
            return Missing();
        return Success(await db.Lessons.Where(l => l.CourseId == courseId).OrderBy(l => l.Position)
            .Select(l => new { l.Id, l.Title, l.Position, l.YoutubeUrl, l.Content }).ToListAsync());
    }

    public async Task<ServiceResult> Exercises(long lessonId)
    {
        if (!await VisibleCourses.AnyAsync(c => c.Lessons.Any(l => l.Id == lessonId)))
            return Missing();
        return Success(await db.Exercises.Where(e => e.LessonId == lessonId).OrderBy(e => e.Position)
            .Select(e => new { e.Id, e.Position, e.Prompt, e.YoutubeUrl }).ToListAsync());
    }

    public async Task<ServiceResult> AddCourse(CreateCourse input)
    {
        var course = new Course { Title = input.Title.Trim(), Description = input.Description?.Trim(), IsDraft = true };
        db.Courses.Add(course);
        await db.SaveChangesAsync();
        return Created(new { course.Id, course.Title, course.Description, course.IsPublished });
    }

    public async Task<ServiceResult> AddLesson(long courseId, CreateLesson input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var course = await VisibleCourses.Where(c => c.Id == courseId)
            .Select(c => new { c.IsPublished }).SingleOrDefaultAsync();
        if (course is null)
            return Missing();
        var lesson = new Lesson
        {
            CourseId = courseId, Title = input.Title.Trim(), Position = input.Position,
            YoutubeUrl = input.YoutubeUrl, Content = input.Content ?? ""
        };
        db.Lessons.Add(lesson);
        var result = await SavePosition(() => lesson.Id);
        if (result.Kind == ResultKind.Conflict)
            return result;
        if (course.IsPublished && !await IsOrdered(courseId))
            return InvalidOrder();
        await transaction.CommitAsync();
        return result;
    }

    public async Task<ServiceResult> AddExercise(long lessonId, CreateExercise input)
    {
        if (!await VisibleCourses.AnyAsync(c => c.Lessons.Any(l => l.Id == lessonId)))
            return Missing();
        var exercise = new Exercise
        {
            LessonId = lessonId, Position = input.Position, Prompt = input.Prompt, YoutubeUrl = input.YoutubeUrl
        };
        db.Exercises.Add(exercise);
        return await SavePosition(() => exercise.Id);
    }

    private async Task<ServiceResult> SavePosition(Func<long>? getId = null)
    {
        try
        {
            await db.SaveChangesAsync();
            return getId is null ? Done() : Created(new { id = getId() });
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict("ลำดับนี้ถูกใช้แล้ว");
        }
    }
}

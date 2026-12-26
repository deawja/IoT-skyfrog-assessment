using System.Security.Claims;
using Learn_IoT.Contracts;
using Learn_IoT.Data;
using Learn_IoT.Models;
using Microsoft.EntityFrameworkCore;
using static Learn_IoT.Services.ServiceResult;

namespace Learn_IoT.Services;

public class ActivityRoundService(ApplicationDbContext db, CampService camp, IHttpContextAccessor accessor, CampRealtimeService realtime)
{
    private ClaimsPrincipal User => accessor.HttpContext!.User;
    private long UserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private bool CanTeach(CampSession session) =>
        User.IsInRole(nameof(UserRole.Admin)) || session.InstructorId == UserId;

    // PUT /api/camp/sessions/{id}/open — เปิดคาบในห้องเรียน
    public async Task<ServiceResult> Open(long id, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await camp.LockRoom(token);
        var session = await db.CampSessions.FindAsync([id], token);
        if (session is null) return Missing();
        if (!CanTeach(session)) return Forbidden();
        if (session.Status == CampSessionStatus.Active) return Done();
        if (session.Status == CampSessionStatus.Completed) return Conflict("คาบนี้ปิดแล้ว");
        if (await db.CampSessions.AnyAsync(s => s.Status == CampSessionStatus.Active, token))
            return Conflict("กรุณาปิดคาบที่กำลังสอนก่อน");
        session.Status = CampSessionStatus.Active;
        session.OpenedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        await realtime.Session(id);
        return Done();
    }

    // PUT /api/camp/sessions/{id}/close — ปิดคาบพร้อมโจทย์ที่เปิดอยู่
    public async Task<ServiceResult> Close(long id, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await camp.LockRoom(token);
        var session = await db.CampSessions.FindAsync([id], token);
        if (session is null) return Missing();
        if (!CanTeach(session)) return Forbidden();
        if (session.Status == CampSessionStatus.Completed) return Done();
        if (session.Status != CampSessionStatus.Active) return Conflict("ยังไม่ได้เปิดคาบ");
        session.Status = CampSessionStatus.Completed;
        session.ClosedAt = DateTimeOffset.UtcNow;
        await db.ActivityRounds.Where(r => r.SessionId == id && r.EndedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.EndedAt, session.ClosedAt), token);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        await realtime.Session(id);
        return Done();
    }

    // POST /api/camp/sessions/{id}/rounds — เริ่มโจทย์แรก
    // POST /api/camp/sessions/{id}/rounds/{roundId}/next — จบรอบเดิมและเปิดโจทย์ใหม่
    public async Task<ServiceResult> Start(long id, long? roundId, StartRound input, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await camp.LockRoom(token);
        var session = await db.CampSessions.FindAsync([id], token);
        if (session is null) return Missing();
        if (!CanTeach(session)) return Forbidden();
        if (session.Status != CampSessionStatus.Active) return Conflict("ต้องเปิดคาบก่อนเริ่มโจทย์");
        var current = await db.ActivityRounds.SingleOrDefaultAsync(r => r.SessionId == id && r.EndedAt == null, token);
        if (current?.Id != roundId) return Conflict("รอบเปลี่ยนแล้ว กรุณาโหลดข้อมูลใหม่");
        var now = DateTimeOffset.UtcNow;
        if (current != null)
        {
            current.EndedAt = now;
            await db.SaveChangesAsync(token);
        }
        var round = new ActivityRound
        {
            SessionId = id, Title = input.Title.Trim(), StartedAt = now,
            SourceCodeUrl = input.SourceCodeUrl,
            RoundNumber = (current?.RoundNumber ?? 0) + 1
        };
        db.ActivityRounds.Add(round);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        await realtime.Rounds(id);
        return Created(new { round.Id, round.RoundNumber, round.Title, round.SourceCodeUrl, round.StartedAt });
    }

    // PUT /api/camp/sessions/{id}/slides — เปลี่ยนหรือลบลิงก์สไลด์ประจำคาบ
    public async Task<ServiceResult> Slides(long id, SessionSlides input, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await camp.LockRoom(token);
        var session = await db.CampSessions.FindAsync([id], token);
        if (session is null) return Missing();
        if (!CanTeach(session)) return Forbidden();
        session.SlidesUrl = input.SlidesUrl;
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        await realtime.Rounds(id);
        return Done();
    }

    // PUT /api/camp/sessions/{id}/rounds/{roundId} — แก้โจทย์และลิงก์โค้ดโดยคงผลการทำโจทย์
    public async Task<ServiceResult> Edit(long id, long roundId, StartRound input, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await camp.LockRoom(token);
        var session = await db.CampSessions.FindAsync([id], token);
        if (session is null) return Missing();
        if (!CanTeach(session)) return Forbidden();
        var round = await db.ActivityRounds.SingleOrDefaultAsync(r => r.Id == roundId && r.SessionId == id, token);
        if (round is null) return Missing();
        round.Title = input.Title.Trim();
        round.SourceCodeUrl = input.SourceCodeUrl;
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        await realtime.Rounds(id);
        return Done();
    }

    // PUT / DELETE /api/camp/sessions/{id}/rounds/{roundId}/completion — กดเสร็จหรือยกเลิก
    public async Task<ServiceResult> Completion(long id, long roundId, bool complete, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        // Hold a shared session lock until commit so the instructor cannot advance mid-request.
        var active = await db.CampSessions.FromSql($"SELECT * FROM [CampSessions] WITH (HOLDLOCK) WHERE Id = {id}")
            .AnyAsync(s => s.Status == CampSessionStatus.Active, token);
        if (!active || !await db.ActivityRounds.FromSql($"SELECT * FROM [ActivityRounds] WITH (HOLDLOCK) WHERE Id = {roundId}")
            .AnyAsync(r => r.SessionId == id && r.EndedAt == null, token))
            return Conflict("รอบนี้ไม่ได้เปิดอยู่");
        var student = UserId;
        if (!await db.SeatAssignments.AnyAsync(a => a.SessionId == id && a.StudentId == student, token))
            return Forbidden();
        // Match /help/mine so private staff observations cannot be inferred from completion.
        if (complete && await db.HelpRequests.FromSql($"""
            SELECT * FROM [HelpRequests] WITH (HOLDLOCK)
            WHERE SessionId = {id} AND StudentId = {student} AND ClosedAt IS NULL
            """).AnyAsync(r => r.ReportedById == student || r.StudentReason != null || r.AssignedTaId != null, token))
            return Conflict("ยังมีคำขอความช่วยเหลืออยู่ กรุณาตรวจสอบสถานะก่อนกดทำโจทย์เสร็จ");
        var entry = await db.RoundCompletions.FromSql($"""
            SELECT * FROM [RoundCompletions] WITH (UPDLOCK, HOLDLOCK)
            WHERE RoundId = {roundId} AND StudentId = {student}
            """).SingleOrDefaultAsync(token);
        if (complete && entry is null)
            db.RoundCompletions.Add(new RoundCompletion { RoundId = roundId, StudentId = student, CompletedAt = DateTimeOffset.UtcNow });
        if (!complete && entry != null)
            db.RoundCompletions.Remove(entry);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        await realtime.Rounds(id);
        return Done();
    }

    // GET /api/camp/sessions/{id}/rounds — ประวัติและยอดเสร็จของแต่ละโจทย์
    public async Task<ServiceResult> Rounds(long id, CancellationToken token)
    {
        var session = await db.CampSessions.Where(s => s.Id == id)
            .Select(s => new { s.Status, s.SlidesUrl, totalStudents = s.SeatAssignments.Count }).SingleOrDefaultAsync(token);
        if (session is null) return Missing();
        var staff = User.IsInRole(nameof(UserRole.Admin)) || User.IsInRole(nameof(UserRole.Ta));
        var student = UserId;
        var rounds = await db.ActivityRounds.Where(r => r.SessionId == id)
            .OrderByDescending(r => r.RoundNumber).Select(r => new
            {
                r.Id, r.RoundNumber, r.Title, r.SourceCodeUrl, r.StartedAt, r.EndedAt,
                completedCount = r.Completions.Count,
                isCompleted = r.Completions.Any(c => c.StudentId == student),
                completedStudentIds = r.Completions.Where(c => staff).Select(c => c.StudentId).ToList()
            }).ToListAsync(token);
        return Success(new { session.Status, session.SlidesUrl, session.totalStudents,
            currentRoundId = rounds.FirstOrDefault(r => r.EndedAt == null)?.Id, rounds });
    }
}

using System.Security.Claims;
using Learn_IoT.Contracts;
using Learn_IoT.Data;
using Learn_IoT.Models;
using Microsoft.EntityFrameworkCore;
using static Learn_IoT.Services.ServiceResult;

namespace Learn_IoT.Services;

public class CampService(ApplicationDbContext db, IHttpContextAccessor accessor, CampRealtimeService realtime)
{
    private ClaimsPrincipal User => accessor.HttpContext!.User;
    private long UserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // GET /api/camp/sessions — ดูรายการคาบเรียนและจำนวนที่นั่งว่าง
    public async Task<ServiceResult> Sessions(CancellationToken token)
    {
        var sessions = await db.CampSessions.OrderByDescending(s => s.Id)
            .Select(s => new
            {
                s.Id, s.SessionDate, s.Title, s.Status, s.OpenedAt, s.ClosedAt, s.DeskCount, s.InstructorId,
                instructorName = db.UserAccounts.Where(u => u.Id == s.InstructorId)
                    .Select(u => u.DisplayName).FirstOrDefault(),
                availableSeats = s.DeskCount * SeatAssignment.SeatsPerDesk - s.SeatAssignments.Count
            }).ToListAsync(token);
        return Success(sessions);
    }

    private Task<bool> IsInstructor(long id, CancellationToken token) =>
        db.UserAccounts.AnyAsync(u => u.Id == id && u.Role == UserRole.Ta, token);

    // POST /api/camp/sessions — สร้างคาบเรียนและกำหนดผังโต๊ะ
    public async Task<ServiceResult> Create(CreateCampSession input, CancellationToken token)
    {
        if (!await IsInstructor(input.InstructorId, token))
            return BadRequest("กรุณาเลือกผู้สอนจากบัญชี TA");

        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await LockRoom(token);
        var date = input.SessionDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var existing = await db.CampSessions.Where(s => s.SessionDate == date)
            .OrderByDescending(s => s.Id).FirstOrDefaultAsync(token);
        if (existing != null && existing.DeskCount != input.DeskCount)
            return Conflict($"วันนี้มีผังอยู่แล้ว {existing.DeskCount} โต๊ะ");

        var session = new CampSession
        {
            SessionDate = date, Title = input.Title?.Trim(),
            DeskCount = input.DeskCount, InstructorId = input.InstructorId
        };
        db.CampSessions.Add(session);
        await db.SaveChangesAsync(token);
        if (existing != null)
            await CopyAssignments(existing.Id, session.Id, token);
        await transaction.CommitAsync(token);
        await realtime.Layout();
        return Created(new { session.Id, session.SessionDate, session.Title, session.Status, session.DeskCount, session.InstructorId });
    }

    // One room: serialize changes to the daily layout, including creation of the first session.
    internal Task LockRoom(CancellationToken token) => db.Database.ExecuteSqlRawAsync("""
        DECLARE @result int;
        EXEC @result = sys.sp_getapplock @Resource='CampRoom', @LockMode='Exclusive',
            @LockOwner='Transaction', @LockTimeout=10000;
        IF @result < 0 THROW 51000, 'Room lock timeout', 1;
        """, token);

    private IQueryable<CampSession> Day(CampSession session) => session.SessionDate.HasValue
        ? db.CampSessions.Where(s => s.SessionDate == session.SessionDate)
        : db.CampSessions.Where(s => s.Id == session.Id);

    private async Task CopyAssignments(long source, long target, CancellationToken token)
    {
        var seats = await db.SeatAssignments.AsNoTracking().Where(a => a.SessionId == source)
            .Where(a => db.UserAccounts.Any(u => u.Id == a.StudentId && u.Role == UserRole.CampStudent))
            .ToListAsync(token);
        var participants = await db.CampParticipants.Where(p => p.SessionId == target)
            .Select(p => p.StudentId).ToHashSetAsync(token);
        foreach (var seat in seats)
        {
            if (!participants.Contains(seat.StudentId))
                db.CampParticipants.Add(new CampParticipant { SessionId = target, StudentId = seat.StudentId });
            seat.SessionId = target;
            db.SeatAssignments.Add(seat);
        }
        await db.SaveChangesAsync(token);
    }

    // PUT /api/camp/sessions/{id}/copy-seats/{sourceId} — คัดลอกที่นั่งไปทุกคาบในวันใหม่
    public async Task<ServiceResult> CopySeats(long id, long sourceId, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await LockRoom(token);
        var target = await db.CampSessions.FindAsync([id], token);
        var source = await db.CampSessions.FindAsync([sourceId], token);
        if (target is null || source is null)
            return Missing();
        if (id == sourceId || target.SessionDate is null || source.SessionDate >= target.SessionDate)
            return BadRequest("เลือกคาบต้นทางจากวันก่อนหน้า");
        var day = await Day(target).Include(s => s.SeatAssignments).ToListAsync(token);
        if (day.Any(s => s.Status != CampSessionStatus.Upcoming || s.SeatAssignments.Count > 0))
            return Conflict("ต้องคัดลอกก่อนเปิดคาบแรกและก่อนมีการจอง");
        if (await db.SeatAssignments.AnyAsync(a => a.SessionId == sourceId && a.DeskNumber > target.DeskCount, token))
            return Conflict("จำนวนโต๊ะปลายทางไม่พอสำหรับที่นั่งเดิม");
        foreach (var session in day)
            await CopyAssignments(sourceId, session.Id, token);
        await transaction.CommitAsync(token);
        await realtime.Layout();
        return Done();
    }

    // PUT /api/camp/sessions/{id}/layout — แก้ไขจำนวนโต๊ะและผู้สอน
    public async Task<ServiceResult> Update(long id, CampLayout input, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await LockRoom(token);
        var session = await db.CampSessions.FindAsync([id], token);
        if (session is null)
            return Missing();
        if (!await IsInstructor(input.InstructorId, token))
            return BadRequest("กรุณาเลือกผู้สอนจากบัญชี TA");
        if (await db.SeatAssignments.AnyAsync(s => s.SessionId == id && s.DeskNumber > input.DeskCount, token))
            return Conflict("มีผู้จองโต๊ะที่จะถูกนำออก กรุณาย้ายที่นั่งก่อน");

        if (session.Status != CampSessionStatus.Upcoming)
            return Conflict("แก้ไขได้เฉพาะคาบที่ยังไม่เปิด");
        if (input.DeskCount != session.DeskCount)
        {
            if (await Day(session).AnyAsync(s => s.Status != CampSessionStatus.Upcoming, token))
                return Conflict("วันนี้เริ่มเรียนแล้ว ไม่สามารถเปลี่ยนผังได้");
            await Day(session).ExecuteUpdateAsync(set => set.SetProperty(s => s.DeskCount, input.DeskCount), token);
        }
        session.InstructorId = input.InstructorId;
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        await realtime.Layout();
        return Done();
    }

    // GET /api/camp/sessions/{id}/layout — ดูผังโต๊ะและสถานะที่นั่ง
    public async Task<ServiceResult> Layout(long id, CancellationToken token)
    {
        var staff = User.IsInRole(nameof(UserRole.Ta)) || User.IsInRole(nameof(UserRole.Admin));
        var session = await db.CampSessions.Where(s => s.Id == id).Select(s => new
        {
            s.Id, s.SessionDate, s.Title, s.Status, s.OpenedAt, s.ClosedAt, s.DeskCount, s.InstructorId,
            seats = s.SeatAssignments.Select(a => new
            {
                a.DeskNumber, a.SeatNumber, a.StudentId,
                name = staff ? db.UserAccounts.Where(u => u.Id == a.StudentId)
                    .Select(u => u.DisplayName).FirstOrDefault() : null
            }).ToList()
        }).SingleOrDefaultAsync(token);
        if (session is null)
            return Missing();

        var assigned = session.seats.ToDictionary(a => (a.DeskNumber, a.SeatNumber));
        var userId = UserId;
        var desks = Enumerable.Range(1, session.DeskCount).Select(number => new
        {
            deskNumber = number,
            row = (number - 1) / SeatAssignment.Columns + 1,
            column = (number - 1) % SeatAssignment.Columns + 1,
            seats = Enumerable.Range(1, SeatAssignment.SeatsPerDesk).Select(seat =>
            {
                assigned.TryGetValue((number, seat), out var occupant);
                return new SeatView(number, seat, occupant != null, occupant?.StudentId == userId,
                    occupant?.name, staff ? occupant?.StudentId : null);
            })
        });
        return Success(new
        {
            session.Id, session.SessionDate, session.Title, session.Status, session.DeskCount, session.InstructorId,
            columns = SeatAssignment.Columns, seatsPerDesk = SeatAssignment.SeatsPerDesk,
            availableSeats = session.DeskCount * SeatAssignment.SeatsPerDesk - assigned.Count, desks
        });
    }

    // PUT /api/camp/sessions/{id}/my-seat — จองหรือย้ายที่นั่งของผู้ใช้ที่เข้าสู่ระบบ
    public async Task<ServiceResult> Reserve(long id, ReserveSeat input, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await LockRoom(token);
        var session = await db.CampSessions.FindAsync([id], token);
        if (session is null)
            return Missing();
        if (session.Status == CampSessionStatus.Completed)
            return Conflict("คาบนี้ปิดแล้ว");
        if (input.DeskNumber > session.DeskCount)
            return BadRequest("เลขโต๊ะอยู่นอกผัง");

        var student = UserId;
        var day = Day(session);
        var mine = await db.SeatAssignments.Where(a => a.StudentId == student &&
            day.Any(s => s.Id == a.SessionId)).ToListAsync(token);
        if (mine.Any(a => a.DeskNumber != input.DeskNumber || a.SeatNumber != input.SeatNumber)
            && await day.AnyAsync(s => s.Status != CampSessionStatus.Upcoming, token))
            return Conflict("เริ่มเรียนแล้ว ใช้ที่นั่งเดิมตลอดวัน");
        var ids = await day.Where(s => s.Status != CampSessionStatus.Completed).Select(s => s.Id).ToListAsync(token);
        if (await db.SeatAssignments.AnyAsync(a => ids.Contains(a.SessionId) && a.StudentId != student &&
            a.DeskNumber == input.DeskNumber && a.SeatNumber == input.SeatNumber, token))
            return Conflict("ที่นั่งนี้มีผู้จองแล้ว");

        var participants = await db.CampParticipants.Where(p => p.StudentId == student && ids.Contains(p.SessionId))
            .Select(p => p.SessionId).ToHashSetAsync(token);
        foreach (var sessionId in ids)
        {
            var seat = mine.SingleOrDefault(a => a.SessionId == sessionId);
            if (seat is null)
            {
                if (!participants.Contains(sessionId))
                    db.CampParticipants.Add(new CampParticipant { SessionId = sessionId, StudentId = student });
                seat = new SeatAssignment { SessionId = sessionId, StudentId = student };
                db.SeatAssignments.Add(seat);
            }
            seat.DeskNumber = input.DeskNumber;
            seat.SeatNumber = input.SeatNumber;
        }
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        await realtime.Layout();
        var current = await db.SeatAssignments.FindAsync([id, student], token);
        return Success(current!);
    }

    // DELETE /api/camp/sessions/{id}/my-seat — ยกเลิกที่นั่งทั้งวันก่อนเริ่มเรียน
    public async Task<ServiceResult> Release(long id, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await LockRoom(token);
        var session = await db.CampSessions.FindAsync([id], token);
        if (session is null)
            return Missing();
        var day = Day(session);
        if (await day.AnyAsync(s => s.Status != CampSessionStatus.Upcoming, token))
            return Conflict("เริ่มเรียนแล้ว ใช้ที่นั่งเดิมตลอดวัน");
        await db.SeatAssignments.Where(a => a.StudentId == UserId && day.Any(s => s.Id == a.SessionId))
            .ExecuteDeleteAsync(token);
        await transaction.CommitAsync(token);
        await realtime.Layout();
        return Done();
    }
}

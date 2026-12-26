using System.Security.Claims;
using Learn_IoT.Contracts;
using Learn_IoT.Data;
using Learn_IoT.Models;
using Microsoft.EntityFrameworkCore;
using static Learn_IoT.Services.ServiceResult;

namespace Learn_IoT.Services;

public class CampHelpService(ApplicationDbContext db, IHttpContextAccessor accessor, CampRealtimeService realtime)
{
    private long UserId => long.Parse(accessor.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // POST /api/camp/sessions/{sessionId}/help — นักเรียนแจ้งปัญหาของตนเอง
    public Task<ServiceResult> Ask(long sessionId, RequestHelp input, CancellationToken token)
    {
        if (input.Reason is not (HelpReason.Error or HelpReason.RaisedHand or HelpReason.Other))
            return Task.FromResult(BadRequest("เลือก Error, RaisedHand หรือ Other"));
        return Open(sessionId, UserId, input.Reason.Value, input.Details, token);
    }

    // POST /api/camp/sessions/{sessionId}/students/{studentId}/help — ทีมงานแจ้งแทน
    public Task<ServiceResult> Report(long sessionId, long studentId, StaffNote input, CancellationToken token) =>
        Open(sessionId, studentId, HelpReason.StaffObservation, input.Note, token);

    // Serialize duplicate reports for this participant, including simultaneous TA and student reports.
    private Task<CampParticipant?> LockParticipant(long sessionId, long studentId, CancellationToken token) =>
        db.CampParticipants.FromSql($"""
            SELECT * FROM [CampParticipants] WITH (UPDLOCK, HOLDLOCK)
            WHERE [SessionId] = {sessionId} AND [StudentId] = {studentId}
            """).SingleOrDefaultAsync(token);

    private async Task<ServiceResult> Open(long sessionId, long studentId, HelpReason reason,
        string? details, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        if (!await db.CampSessions.FromSql($"SELECT * FROM [CampSessions] WITH (HOLDLOCK) WHERE Id = {sessionId}")
            .AnyAsync(s => s.Status == CampSessionStatus.Active, token))
            return Conflict("ขอความช่วยเหลือได้ระหว่างเปิดคาบเท่านั้น");
        if (!await db.SeatAssignments.AnyAsync(a => a.SessionId == sessionId && a.StudentId == studentId, token))
            return Missing();
        if (await LockParticipant(sessionId, studentId, token) is null)
            return Missing();

        var request = await db.HelpRequests.FromSql($"""
            SELECT * FROM [HelpRequests] WITH (UPDLOCK, HOLDLOCK)
            WHERE [SessionId] = {sessionId} AND [StudentId] = {studentId} AND [ClosedAt] IS NULL
            """).SingleOrDefaultAsync(token);
        var isNew = request is null;
        if (request is null)
        {
            request = new HelpRequest
            {
                SessionId = sessionId, StudentId = studentId, ReportedById = UserId,
                Reason = reason, Details = details?.Trim(), CreatedAt = DateTimeOffset.UtcNow
            };
            db.HelpRequests.Add(request);
        }
        else if (reason != HelpReason.StaffObservation && request.Reason == HelpReason.StaffObservation
            && request.StudentReason is null)
        {
            request.StudentReason = reason;
            request.StudentDetails = details?.Trim();
        }
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        await realtime.Help(sessionId, request.Id, statusChanged: false);
        var result = new MyHelpView(request.Id, request.Status);
        return isNew ? Created(result) : Success(result);
    }

    // GET /api/camp/sessions/{sessionId}/help/mine — คำขอของตนเองและเคสที่ TA กำลังช่วย
    public async Task<ServiceResult> Mine(long sessionId, CancellationToken token)
    {
        var student = UserId;
        var requests = await db.HelpRequests.AsNoTracking()
            .Where(r => r.SessionId == sessionId && r.StudentId == student &&
                (r.ReportedById == student || r.StudentReason != null ||
                    (r.AssignedTaId != null && r.ClosedAt == null)))
            .OrderByDescending(r => r.Id).ToListAsync(token);
        return Success(requests.Select(r => new MyHelpView(r.Id, r.Status)));
    }

    // GET /api/camp/sessions/{sessionId}/help — คิวที่ยังไม่ปิดและตำแหน่งที่นั่งล่าสุด
    public async Task<ServiceResult> Queue(long sessionId, CancellationToken token)
    {
        var otherSessionId = await db.HelpRequests
            .Where(r => r.AssignedTaId == UserId && r.ClosedAt == null && r.SessionId != sessionId)
            .Select(r => (long?)r.SessionId).FirstOrDefaultAsync(token);
        var queue = await db.HelpRequests.AsNoTracking()
            .Where(r => r.SessionId == sessionId && r.ClosedAt == null)
            .OrderBy(r => r.CreatedAt).ThenBy(r => r.Id)
            .Select(r => new
            {
                request = r,
                studentName = db.UserAccounts.Where(u => u.Id == r.StudentId).Select(u => u.DisplayName).FirstOrDefault(),
                assignedName = db.UserAccounts.Where(u => u.Id == r.AssignedTaId).Select(u => u.DisplayName).FirstOrDefault(),
                seat = db.SeatAssignments.Where(s => s.SessionId == sessionId && s.StudentId == r.StudentId)
                    .Select(s => new { s.DeskNumber, s.SeatNumber }).FirstOrDefault()
            }).ToListAsync(token);
        return Success(queue.Select(x => new
        {
            requestId = x.request.Id, x.request.StudentId, x.studentName, x.seat,
            x.request.Reason, x.request.Details, x.request.StudentReason, x.request.StudentDetails,
            x.request.CreatedAt, x.request.Status, x.request.AssignedTaId, x.assignedName,
            isMine = x.request.AssignedTaId == UserId,
            myOtherSessionId = otherSessionId
        }).ToList());
    }

    private IQueryable<HelpRequest> Active(long sessionId, long requestId) =>
        db.HelpRequests.Where(r => r.SessionId == sessionId && r.Id == requestId && r.ClosedAt == null);

    // PUT /api/camp/sessions/{sessionId}/help/{requestId}/claim — รับเคสได้ทีละคน
    public async Task<ServiceResult> Claim(long sessionId, long requestId, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await LockAccount(UserId, token);
        if (await db.HelpRequests.AnyAsync(r => r.AssignedTaId == UserId && r.ClosedAt == null, token))
            return Conflict("กรุณาปิดเคสหรือคืนคิวที่กำลังช่วยก่อนรับเคสใหม่");
        var updated = await Active(sessionId, requestId).Where(r => r.AssignedTaId == null)
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.AssignedTaId, UserId), token);
        if (updated != 1) return Conflict("เคสไม่อยู่ในคิวรอแล้ว กรุณาโหลดคิวใหม่");
        await transaction.CommitAsync(token);
        await realtime.Help(sessionId, requestId);
        return Done();
    }

    // PUT /api/camp/sessions/{sessionId}/help/{requestId}/release — ผู้รับเคสคืนงานเข้าคิว
    public async Task<ServiceResult> Release(long sessionId, long requestId, CancellationToken token)
    {
        var updated = await Active(sessionId, requestId).Where(r => r.AssignedTaId == UserId)
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.AssignedTaId, (long?)null), token);
        if (updated == 1) await realtime.Help(sessionId, requestId);
        return updated == 1 ? Done() : Conflict("คืนได้เฉพาะเคสที่คุณกำลังช่วย");
    }

    // PUT /api/camp/sessions/{sessionId}/help/{requestId}/close — ผู้รับเคสยืนยันว่าช่วยเสร็จแล้ว
    public async Task<ServiceResult> Close(long sessionId, long requestId, CancellationToken token)
    {
        var updated = await Active(sessionId, requestId).Where(r => r.AssignedTaId == UserId)
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.ClosedAt, DateTimeOffset.UtcNow), token);
        if (updated == 1) await realtime.Help(sessionId, requestId);
        return updated == 1 ? Done() : Conflict("ปิดได้เฉพาะเคสที่คุณกำลังช่วย");
    }

    // PUT /api/camp/sessions/{sessionId}/students/{studentId}/follow-up — บันทึกว่าต้องช่วยติดตามการเรียน
    public async Task<ServiceResult> Follow(long sessionId, long studentId, StaffNote input, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        if (await LockParticipant(sessionId, studentId, token) is null)
            return Missing();
        await LockAccount(studentId, token);
        var current = db.StudentFollowUps.Where(f => f.StudentId == studentId && f.ResolvedAt == null);
        var note = input.Note?.Trim();
        var previous = await current.OrderByDescending(f => f.CreatedAt).ToListAsync(token);
        if (previous.Count != 1 || previous[0].Note != note)
        {
            var now = DateTimeOffset.UtcNow;
            if (previous.Count > 0)
            {
                foreach (var record in previous) record.ResolvedAt = now;
                await db.SaveChangesAsync(token);
            }
            db.StudentFollowUps.Add(new StudentFollowUp
            {
                SessionId = sessionId, StudentId = studentId, RecordedById = UserId,
                CreatedAt = now, Note = note
            });
            await db.SaveChangesAsync(token);
        }
        await transaction.CommitAsync(token);
        await realtime.FollowUps(sessionId);
        return Done();
    }

    // GET /api/camp/sessions/{sessionId}/follow-ups — รายการติดตามส่วนตัวของทีมงาน
    public async Task<ServiceResult> FollowUps(long sessionId, CancellationToken token) =>
        Success(await db.StudentFollowUps.Where(f => f.ResolvedAt == null &&
                db.CampParticipants.Any(p => p.StudentId == f.StudentId && p.SessionId == sessionId) &&
                !db.StudentFollowUps.Any(other => other.StudentId == f.StudentId && other.ResolvedAt == null && other.Id > f.Id))
            .OrderBy(f => f.CreatedAt).Select(f => new
            {
                f.StudentId, f.Note, f.CreatedAt,
                studentName = db.UserAccounts.Where(u => u.Id == f.StudentId).Select(u => u.DisplayName).FirstOrDefault(),
                recordedBy = db.UserAccounts.Where(u => u.Id == f.RecordedById).Select(u => u.DisplayName).FirstOrDefault()
            }).ToListAsync(token));

    // DELETE /api/camp/sessions/{sessionId}/students/{studentId}/follow-up — จบการติดตามโดยเก็บประวัติ
    public async Task<ServiceResult> Resolve(long sessionId, long studentId, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        if (await LockParticipant(sessionId, studentId, token) is null)
            return Missing();
        await LockAccount(studentId, token);
        await db.StudentFollowUps.Where(f => f.StudentId == studentId && f.ResolvedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(f => f.ResolvedAt, DateTimeOffset.UtcNow), token);
        await transaction.CommitAsync(token);
        await realtime.FollowUps(sessionId);
        return Done();
    }

    // Serialize claims per TA and follow-up changes per student across sessions.
    private Task LockAccount(long accountId, CancellationToken token) =>
        db.UserAccounts.FromSql($"SELECT * FROM [UserAccounts] WITH (UPDLOCK,HOLDLOCK) WHERE Id = {accountId}")
            .SingleAsync(token);
}

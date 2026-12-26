using Learn_IoT.Models;
using Learn_IoT.Data;
using Microsoft.EntityFrameworkCore;
using static Learn_IoT.Services.ServiceResult;

namespace Learn_IoT.Services;

public class AdminUsersService(ApplicationDbContext db, IHttpContextAccessor accessor)
{
    private bool IsAdmin => accessor.HttpContext!.User.IsInRole(nameof(UserRole.Admin));

    public async Task<ServiceResult> Users(string? search, CancellationToken token)
    {
        var users = db.UserAccounts.AsQueryable();
        if (!IsAdmin)
            users = users.Where(u => u.Role == UserRole.Student || u.Role == UserRole.CampStudent);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            users = users.Where(u => u.DisplayName.Contains(term) || u.Email.Contains(term));
        }
        var results = await users.OrderBy(u => u.DisplayName).ThenBy(u => u.Id)
            .Take(51).Select(u => new { u.Id, u.DisplayName, u.Email, u.Role }).ToListAsync(token);
        return Success(new
        {
            hasMore = results.Count > 50,
            users = results.Take(50).Select(u => new { u.Id, u.DisplayName, u.Email, role = u.Role.ToString() })
        });
    }

    public Task<ServiceResult> SetStudent(long id, CancellationToken token) =>
        ChangeRole(id, UserRole.Student, token);

    public Task<ServiceResult> AddCampStudent(long id, CancellationToken token) =>
        ChangeRole(id, UserRole.CampStudent, token);

    public Task<ServiceResult> PromoteToTa(long id, CancellationToken token) =>
        ChangeRole(id, UserRole.Ta, token);

    private async Task<ServiceResult> ChangeRole(long id, UserRole role, CancellationToken token)
    {
        var user = await db.UserAccounts.FindAsync([id], token);
        if (user is null)
            return Missing();
        if (!IsAdmin && (user.Role is UserRole.Ta or UserRole.Admin || role == UserRole.Ta))
            return Forbidden();
        if (user.Role == UserRole.Admin)
            return Conflict("บัญชีนี้เป็น Admin อยู่แล้ว");

        if (user.Role == UserRole.Ta && role != UserRole.Ta)
        {
            if (await db.CampSessions.AnyAsync(s => s.InstructorId == id &&
                s.Status != CampSessionStatus.Completed, token))
                return Conflict("กรุณาเปลี่ยนผู้สอนหรือปิดคาบที่ TA คนนี้รับผิดชอบก่อน");
            if (await db.HelpRequests.AnyAsync(r => r.AssignedTaId == id && r.ClosedAt == null, token))
                return Conflict("ให้ TA คืนคิวหรือปิดเคสที่รับไว้ก่อนเปลี่ยนสิทธิ์");
        }

        user.Role = role;
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("ข้อมูลผู้ใช้เปลี่ยนไป กรุณาโหลดใหม่");
        }
        return Success(new { user.Id, user.DisplayName, role = user.Role.ToString() });
    }
}

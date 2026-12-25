using Learn_IoT.Models;
using Learn_IoT.Data;
using Microsoft.EntityFrameworkCore;
using static Learn_IoT.Services.ServiceResult;

namespace Learn_IoT.Services;

public class AdminUsersService(ApplicationDbContext db)
{
    public async Task<ServiceResult> Users(string? search, CancellationToken token)
    {
        var users = db.UserAccounts.AsQueryable();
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

    public Task<ServiceResult> AddCampStudent(long id, CancellationToken token) =>
        ChangeRole(id, UserRole.CampStudent, token);

    public Task<ServiceResult> PromoteToTa(long id, CancellationToken token) =>
        ChangeRole(id, UserRole.Ta, token);

    private async Task<ServiceResult> ChangeRole(long id, UserRole role, CancellationToken token)
    {
        var user = await db.UserAccounts.FindAsync([id], token);
        if (user is null)
            return Missing();
        if (user.Role == UserRole.Admin)
            return Conflict("บัญชีนี้เป็น Admin อยู่แล้ว");

        if (user.Role == UserRole.Ta && role == UserRole.CampStudent)
            return Conflict("บัญชีนี้เป็น TA อยู่แล้ว");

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

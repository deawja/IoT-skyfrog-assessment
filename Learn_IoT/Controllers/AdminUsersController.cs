using Learn_IoT.Data;
using Learn_IoT.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Learn_IoT.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class AdminUsersController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Users([FromQuery] string? search, CancellationToken token)
    {
        var users = db.UserAccounts.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            users = users.Where(u => u.DisplayName.Contains(term) || u.Email.Contains(term));
        }
        var results = await users.OrderBy(u => u.DisplayName).ThenBy(u => u.Id)
            .Take(51).Select(u => new { u.Id, u.DisplayName, u.Email, u.Role }).ToListAsync(token);
        return Ok(new
        {
            hasMore = results.Count > 50,
            users = results.Take(50).Select(u => new { u.Id, u.DisplayName, u.Email, role = u.Role.ToString() })
        });
    }

    [HttpPut("{id:long}/ta")]
    public async Task<IActionResult> PromoteToTa(long id, CancellationToken token)
    {
        var user = await db.UserAccounts.FindAsync([id], token);
        if (user is null)
            return NotFound();
        if (user.Role == UserRole.Admin)
            return Conflict(new { message = "บัญชีนี้เป็น Admin อยู่แล้ว" });

        user.Role = UserRole.Ta;
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { message = "ข้อมูลผู้ใช้เปลี่ยนไป กรุณาโหลดใหม่" });
        }
        return Ok(new { user.Id, user.DisplayName, role = user.Role.ToString() });
    }
}

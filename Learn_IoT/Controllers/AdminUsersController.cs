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

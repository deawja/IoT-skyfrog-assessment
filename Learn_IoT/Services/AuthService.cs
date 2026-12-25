using Learn_IoT.Models;
using Learn_IoT.Contracts;
using Learn_IoT.Data;
using Microsoft.EntityFrameworkCore;
using static Learn_IoT.Services.ServiceResult;
using Microsoft.Data.SqlClient;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Learn_IoT.Services;

public class AuthService(ApplicationDbContext db, IPasswordHasher<UserAccount> hasher, IHttpContextAccessor accessor)
{
    private ClaimsPrincipal User => accessor.HttpContext!.User;

    public ServiceResult Me()
    {
        if (User.Identity?.IsAuthenticated != true)
            return Done();
        return Success(new
        {
            id = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
            displayName = User.Identity.Name,
            role = User.FindFirstValue(ClaimTypes.Role)
        });
    }

    public async Task<ServiceResult> Signup(SignupRequest input, CancellationToken token)
    {
        var user = new UserAccount
        {
            DisplayName = input.DisplayName.Trim(),
            Email = input.Email.Trim().ToLowerInvariant(),
            Role = UserRole.Student
        };
        user.PasswordHash = hasher.HashPassword(user, input.Password);
        db.UserAccounts.Add(user);
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict("อีเมลนี้ถูกใช้แล้ว");
        }
        return Created(new { user.Id, user.DisplayName, role = user.Role.ToString() });
    }

    public async Task<ServiceResult> Login(LoginRequest input, CancellationToken token)
    {
        var email = input.Email.Trim().ToLowerInvariant();
        var user = await db.UserAccounts.SingleOrDefaultAsync(u => u.Email == email, token);
        if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, input.Password)
            == PasswordVerificationResult.Failed)
            return Denied("อีเมลหรือรหัสผ่านไม่ถูกต้อง");

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.DisplayName),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        }, CookieAuthenticationDefaults.AuthenticationScheme);
        await accessor.HttpContext!.SignInAsync(new ClaimsPrincipal(identity));
        return Success(new { user.Id, user.DisplayName, role = user.Role.ToString() });
    }

    public async Task<ServiceResult> Logout()
    {
        await accessor.HttpContext!.SignOutAsync();
        return Done();
    }
}

using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Learn_IoT.Data;
using Learn_IoT.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Learn_IoT.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(ApplicationDbContext db, IPasswordHasher<UserAccount> hasher) : ControllerBase
{
    public record SignupRequest(
        [Required, StringLength(100)] string DisplayName,
        [Required, EmailAddress, StringLength(254)] string Email,
        [Required, StringLength(128, MinimumLength = 12)] string Password);

    public record LoginRequest(
        [Required, EmailAddress, StringLength(254)] string Email,
        [Required, StringLength(128)] string Password);

    [HttpGet("me")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Me()
    {
        if (User.Identity?.IsAuthenticated != true)
            return NoContent();
        return Ok(new
        {
            id = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
            displayName = User.Identity.Name,
            role = User.FindFirstValue(ClaimTypes.Role)
        });
    }

    [HttpPost("signup")]
    public async Task<IActionResult> Signup(SignupRequest input, CancellationToken token)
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
            return Conflict(new { message = "อีเมลนี้ถูกใช้แล้ว" });
        }
        return StatusCode(201, new { user.Id, user.DisplayName, role = user.Role.ToString() });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest input, CancellationToken token)
    {
        var email = input.Email.Trim().ToLowerInvariant();
        var user = await db.UserAccounts.SingleOrDefaultAsync(u => u.Email == email, token);
        if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, input.Password)
            == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "อีเมลหรือรหัสผ่านไม่ถูกต้อง" });

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.DisplayName),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        }, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
        return Ok(new { user.Id, user.DisplayName, role = user.Role.ToString() });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }
}

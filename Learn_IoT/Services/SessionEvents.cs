using System.Security.Claims;
using Learn_IoT.Data;
using Learn_IoT.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace Learn_IoT.Services;

public sealed class SessionEvents(ApplicationDbContext db) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        if (!long.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
        {
            context.RejectPrincipal();
            return;
        }
        var role = await db.UserAccounts.Where(u => u.Id == id)
            .Select(u => (UserRole?)u.Role).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
        if (role is null || !context.Principal!.IsInRole(role.Value.ToString()))
            context.RejectPrincipal();
    }
}

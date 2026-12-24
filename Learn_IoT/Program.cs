using Learn_IoT.Data;
using Learn_IoT.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new()
    {
        Title = "Skyfrog API",
        Version = "v1",
        Description = "สมัครด้วยรหัสผ่าน 12–128 ตัวอักษร แล้วเรียก POST /api/auth/login เพื่อให้เบราว์เซอร์เก็บคุกกี้ การเลื่อนผู้ใช้เป็น TA ต้องเข้าสู่ระบบด้วยบัญชี Admin"
    }));
}
builder.Services.AddScoped<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Events.OnValidatePrincipal = async context =>
        {
            var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
            if (!long.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            {
                context.RejectPrincipal();
                return;
            }
            var role = await db.UserAccounts.Where(u => u.Id == id)
                .Select(u => (UserRole?)u.Role).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
            if (role is null || !context.Principal!.IsInRole(role.Value.ToString()))
                context.RejectPrincipal();
        };
    });
builder.Services.AddAuthorization();
var connection = builder.Configuration.GetConnectionString("Skyfrog");
if (string.IsNullOrWhiteSpace(connection))
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("ConnectionStrings__Skyfrog is required.");
    var sql = new SqlConnectionStringBuilder {
        DataSource = "db", UserID = "admin", TrustServerCertificate = true,
        Password = builder.Configuration["DB_PASSWORD"] ?? throw new InvalidOperationException("Missing SQL password")
    };
    sql.InitialCatalog = "Skyfrog";
    connection = sql.ConnectionString;
}
builder.Services.AddScoped(_ => new SqlConnection(connection));
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connection));
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("v1/swagger.json", "Skyfrog API v1"));
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.MapFallbackToFile("{*path:nonfile:regex(^(?!api(/|$)).*)}", "index.html");
}
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();

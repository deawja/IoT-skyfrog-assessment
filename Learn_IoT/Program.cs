using Learn_IoT.Data;
using Learn_IoT.Hubs;
using Learn_IoT.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.Cookies;
using Learn_IoT.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();
builder.Services.AddScoped<LearningRealtimeService>();
builder.Services.AddScoped<CampRealtimeService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<AdminUsersService>();
builder.Services.AddScoped<CoursesService>();
builder.Services.AddScoped<CampService>();
builder.Services.AddScoped<ActivityRoundService>();
builder.Services.AddScoped<CampHelpService>();
builder.Services.AddScoped<StudentLearningService>();
builder.Services.AddScoped<LearningFeedbackService>();
builder.Services.AddScoped<HealthService>();
builder.Services.AddScoped<SessionEvents>();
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
        options.EventsType = typeof(SessionEvents);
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
app.MapHub<CampHub>("/api/camp/hub", options => options.CloseOnAuthenticationExpiration = true);
app.MapHub<LearningHub>("/api/learning/hub", options => options.CloseOnAuthenticationExpiration = true);
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();

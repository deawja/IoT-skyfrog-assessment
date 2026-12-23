using Learn_IoT.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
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
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.MapFallbackToFile("{*path:nonfile:regex(^(?!api(/|$)).*)}", "index.html");
}
app.UseStaticFiles();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();

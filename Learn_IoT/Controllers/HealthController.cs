using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Learn_IoT.Models;

namespace Learn_IoT.Controllers;

[ApiController]
[Route("api/health")]
public class HealthController(SqlConnection db) : ControllerBase
{
    [HttpGet]
    public async Task<DatabaseStatus> Get(CancellationToken token)
    {
        await db.OpenAsync(token);
        using var query = new SqlCommand("SELECT DB_NAME()", db);
        return new DatabaseStatus(DatabaseHealth.Ok, (string)(await query.ExecuteScalarAsync(token))!);
    }
}

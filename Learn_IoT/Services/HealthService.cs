using Learn_IoT.Models;
using Microsoft.Data.SqlClient;

namespace Learn_IoT.Services;

public class HealthService(SqlConnection db)
{
    public async Task<DatabaseStatus> Get(CancellationToken token)
    {
        await db.OpenAsync(token);
        using var query = new SqlCommand("SELECT DB_NAME()", db);
        return new DatabaseStatus(DatabaseHealth.Ok, (string)(await query.ExecuteScalarAsync(token))!);
    }
}

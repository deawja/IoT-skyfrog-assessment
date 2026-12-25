using Learn_IoT.Models;
using Learn_IoT.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Learn_IoT.Controllers;

[ApiController]
[Route("api/health")]
public class HealthController(HealthService service) : ControllerBase
{
    [HttpGet]
    public Task<DatabaseStatus> Get(CancellationToken token) =>
        service.Get(token);
}

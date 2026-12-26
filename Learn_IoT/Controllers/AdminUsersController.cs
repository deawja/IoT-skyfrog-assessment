using Learn_IoT.Models;
using Learn_IoT.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Learn_IoT.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = nameof(UserRole.Admin) + "," + nameof(UserRole.Ta))]
public class AdminUsersController(AdminUsersService service) : ApiControllerBase
{
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Users([FromQuery] string? search, CancellationToken token) =>
        Respond(await service.Users(search, token));

    [HttpPut("{id:long}/camp-student")]
    public async Task<IActionResult> AddCampStudent(long id, CancellationToken token) =>
        Respond(await service.AddCampStudent(id, token));

    [HttpPut("{id:long}/student")]
    public async Task<IActionResult> SetStudent(long id, CancellationToken token) =>
        Respond(await service.SetStudent(id, token));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("{id:long}/ta")]
    public async Task<IActionResult> PromoteToTa(long id, CancellationToken token) =>
        Respond(await service.PromoteToTa(id, token));
}

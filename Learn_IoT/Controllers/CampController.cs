using Learn_IoT.Contracts;
using Learn_IoT.Models;
using Learn_IoT.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Learn_IoT.Controllers;

[ApiController]
[Route("api/camp/sessions")]
[Authorize(Roles = nameof(UserRole.CampStudent) + "," + nameof(UserRole.Ta) + "," + nameof(UserRole.Admin))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CampController(CampService service) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Sessions(CancellationToken token) =>
        Respond(await service.Sessions(token));

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<IActionResult> Create(CreateCampSession input, CancellationToken token) =>
        Respond(await service.Create(input, token));

    [HttpPut("{id:long}/copy-seats/{sourceId:long}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<IActionResult> CopySeats(long id, long sourceId, CancellationToken token) =>
        Respond(await service.CopySeats(id, sourceId, token));

    [HttpPut("{id:long}/layout")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<IActionResult> Update(long id, CampLayout input, CancellationToken token) =>
        Respond(await service.Update(id, input, token));

    [HttpGet("{id:long}/layout")]
    public async Task<IActionResult> Layout(long id, CancellationToken token) =>
        Respond(await service.Layout(id, token));

    [HttpPut("{id:long}/my-seat")]
    [Authorize(Roles = nameof(UserRole.CampStudent))]
    public async Task<IActionResult> Reserve(long id, ReserveSeat input, CancellationToken token) =>
        Respond(await service.Reserve(id, input, token));

    [HttpDelete("{id:long}/my-seat")]
    [Authorize(Roles = nameof(UserRole.CampStudent))]
    public async Task<IActionResult> Release(long id, CancellationToken token) =>
        Respond(await service.Release(id, token));
}

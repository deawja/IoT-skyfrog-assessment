using Learn_IoT.Contracts;
using Learn_IoT.Models;
using Learn_IoT.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Learn_IoT.Controllers;

[ApiController]
[Route("api/camp/sessions/{id:long}")]
[Authorize(Roles = nameof(UserRole.CampStudent) + "," + Staff)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ActivityRoundsController(ActivityRoundService service) : ApiControllerBase
{
    private const string Staff = nameof(UserRole.Admin) + "," + nameof(UserRole.Ta);

    [HttpPut("open"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Open(long id, CancellationToken token) =>
        Respond(await service.Open(id, token));

    [HttpPut("close"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Close(long id, CancellationToken token) =>
        Respond(await service.Close(id, token));

    [HttpPost("rounds"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Start(long id, StartRound input, CancellationToken token) =>
        Respond(await service.Start(id, null, input, token));

    [HttpPost("rounds/{roundId:long}/next"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Next(long id, long roundId, StartRound input, CancellationToken token) =>
        Respond(await service.Start(id, roundId, input, token));

    [HttpPut("slides"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Slides(long id, SessionSlides input, CancellationToken token) =>
        Respond(await service.Slides(id, input, token));

    [HttpPut("rounds/{roundId:long}"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Edit(long id, long roundId, StartRound input, CancellationToken token) =>
        Respond(await service.Edit(id, roundId, input, token));

    [HttpGet("rounds")]
    public async Task<IActionResult> Rounds(long id, CancellationToken token) =>
        Respond(await service.Rounds(id, token));

    [HttpPut("rounds/{roundId:long}/completion"), Authorize(Roles = nameof(UserRole.CampStudent))]
    public async Task<IActionResult> Complete(long id, long roundId, CancellationToken token) =>
        Respond(await service.Completion(id, roundId, true, token));

    [HttpDelete("rounds/{roundId:long}/completion"), Authorize(Roles = nameof(UserRole.CampStudent))]
    public async Task<IActionResult> Undo(long id, long roundId, CancellationToken token) =>
        Respond(await service.Completion(id, roundId, false, token));
}

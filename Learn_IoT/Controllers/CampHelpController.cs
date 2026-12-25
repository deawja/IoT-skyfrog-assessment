using Learn_IoT.Contracts;
using Learn_IoT.Models;
using Learn_IoT.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Learn_IoT.Controllers;

[ApiController]
[Route("api/camp/sessions/{sessionId:long}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CampHelpController(CampHelpService service) : ApiControllerBase
{
    private const string Staff = nameof(UserRole.Ta) + "," + nameof(UserRole.Admin);

    [HttpPost("help")]
    [Authorize(Roles = nameof(UserRole.CampStudent))]
    public async Task<IActionResult> Ask(long sessionId, RequestHelp input, CancellationToken token) =>
        Respond(await service.Ask(sessionId, input, token));

    [HttpGet("help/mine")]
    [Authorize(Roles = nameof(UserRole.CampStudent))]
    public async Task<IActionResult> Mine(long sessionId, CancellationToken token) =>
        Respond(await service.Mine(sessionId, token));

    [HttpPost("students/{studentId:long}/help")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Report(long sessionId, long studentId, StaffNote input, CancellationToken token) =>
        Respond(await service.Report(sessionId, studentId, input, token));

    [HttpGet("help")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Queue(long sessionId, CancellationToken token) =>
        Respond(await service.Queue(sessionId, token));

    [HttpPut("help/{requestId:long}/claim")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Claim(long sessionId, long requestId, CancellationToken token) =>
        Respond(await service.Claim(sessionId, requestId, token));

    [HttpPut("help/{requestId:long}/release")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Release(long sessionId, long requestId, CancellationToken token) =>
        Respond(await service.Release(sessionId, requestId, token));

    [HttpPut("help/{requestId:long}/close")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Close(long sessionId, long requestId, CancellationToken token) =>
        Respond(await service.Close(sessionId, requestId, token));

    [HttpPut("students/{studentId:long}/follow-up")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Follow(long sessionId, long studentId, StaffNote input, CancellationToken token) =>
        Respond(await service.Follow(sessionId, studentId, input, token));

    [HttpGet("follow-ups")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> FollowUps(long sessionId, CancellationToken token) =>
        Respond(await service.FollowUps(sessionId, token));

    [HttpDelete("students/{studentId:long}/follow-up")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Resolve(long sessionId, long studentId, CancellationToken token) =>
        Respond(await service.Resolve(sessionId, studentId, token));
}

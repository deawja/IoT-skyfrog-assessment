using Learn_IoT.Contracts;
using Learn_IoT.Models;
using Learn_IoT.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Learn_IoT.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService service) : ApiControllerBase
{
    [HttpGet("me")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Me() =>
        Respond(service.Me());

    [HttpPost("signup")]
    public async Task<IActionResult> Signup(SignupRequest input, CancellationToken token) =>
        Respond(await service.Signup(input, token));

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest input, CancellationToken token) =>
        Respond(await service.Login(input, token));

    [HttpPost("logout")]
    public async Task<IActionResult> Logout() =>
        Respond(await service.Logout());
}

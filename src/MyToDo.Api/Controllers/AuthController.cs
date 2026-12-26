using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyToDo.Application.Auth;
using MyToDo.Application.Dtos;
using SimpleCQRS;

namespace MyToDo.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new RegisterCommand(request), cancellationToken));

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new LoginCommand(request), cancellationToken));

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserProfile>> Me(CancellationToken cancellationToken) =>
        Ok(await dispatcher.Dispatch(new MeQuery(), cancellationToken));
}

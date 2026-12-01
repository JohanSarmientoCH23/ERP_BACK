using ErpMinero.Api.Contracts.Security;
using ErpMinero.Application.Security.Auth;
using MapsterMapper;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ErpMinero.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(ISender sender, IMapper mapper) : ControllerBase
{
    [HttpPost("bootstrap")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType<AuthTokensResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthTokensResponse>> Bootstrap(
        [FromBody] BootstrapAdminRequest request,
        CancellationToken ct)
    {
        var command = mapper.Map<BootstrapAdminCommand>(request);
        var result = await sender.Send(command, ct);
        return StatusCode(StatusCodes.Status201Created, mapper.Map<AuthTokensResponse>(result));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType<AuthTokensResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthTokensResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken ct)
    {
        var command = mapper.Map<LoginCommand>(request);
        var result = await sender.Send(command, ct);
        return Ok(mapper.Map<AuthTokensResponse>(result));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [ProducesResponseType<AuthTokensResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthTokensResponse>> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken ct)
    {
        var command = mapper.Map<RefreshTokenCommand>(request);
        var result = await sender.Send(command, ct);
        return Ok(mapper.Map<AuthTokensResponse>(result));
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest request,
        CancellationToken ct)
    {
        var command = mapper.Map<LogoutCommand>(request);
        await sender.Send(command, ct);
        return NoContent();
    }

    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken ct)
    {
        var command = mapper.Map<ChangePasswordCommand>(request);
        await sender.Send(command, ct);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CurrentUserResponse>> Me(CancellationToken ct)
    {
        var result = await sender.Send(new GetCurrentUserQuery(), ct);
        return Ok(mapper.Map<CurrentUserResponse>(result));
    }
}

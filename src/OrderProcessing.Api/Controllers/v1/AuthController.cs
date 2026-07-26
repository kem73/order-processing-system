using System.IdentityModel.Tokens.Jwt;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderProcessing.Api.Contracts.Requests.Auth;
using OrderProcessing.Api.Extensions;
using OrderProcessing.Api.Mapping;
using OrderProcessing.Application.Features.Auth.Commands.CreateUser;
using OrderProcessing.Application.Features.Auth.Commands.Logout;
using OrderProcessing.Application.Features.Auth.Commands.RefreshToken;
using OrderProcessing.Application.Features.Auth.Queries;

namespace OrderProcessing.Api.Controllers.v1;

[ApiController]
[Route("api/v{version:apiVersion}/auth")]
[Asp.Versioning.ApiVersion("1.0")]
public sealed class AuthController(ISender sender) : ControllerBase
{
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken) =>
        (await sender.Send(new GetCurrentUserQuery(), cancellationToken)).ToActionResult(this);

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(ApiCommandMapper.ToCommand(request), cancellationToken)).ToActionResult(this);

    [HttpPost("users")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(ApiCommandMapper.ToCommand(request), cancellationToken)).ToActionResult(this);

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        return (await sender.Send(ApiCommandMapper.ToCommand(request, ip), cancellationToken)).ToActionResult(this);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        return (await sender.Send(new RefreshTokenCommand(request.RefreshToken, ip), cancellationToken)).ToActionResult(this);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken cancellationToken)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var jti = User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
        var exp = User.FindFirst(JwtRegisteredClaimNames.Exp)?.Value;
        DateTime? expiresAt = long.TryParse(exp, out var expUnix)
            ? DateTimeOffset.FromUnixTimeSeconds(expUnix).UtcDateTime
            : null;

        return (await sender.Send(new LogoutCommand(request.RefreshToken, jti, expiresAt, ip), cancellationToken))
            .ToActionResult(this);
    }
}

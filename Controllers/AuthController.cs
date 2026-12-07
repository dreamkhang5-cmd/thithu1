using System.Security.Claims;
using GuildManagement.DTOs.Auth;
using GuildManagement.DTOs.Player;
using GuildManagement.Services;
using GuildManagement.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GuildManagement.Controllers;

[ApiController]
[Route("api/auth")]
[Authorize]
[Tags("Auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly TokenService _tokenService;
    private readonly TokenRevocationService _revocation;
    private readonly PlayerService _playerService;

    public AuthController(AuthService authService, TokenService tokenService, TokenRevocationService revocation, PlayerService playerService)
    {
        _authService = authService;
        _tokenService = tokenService;
        _revocation = revocation;
        _playerService = playerService;
    }

    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [AllowAnonymous]
    public async Task<ActionResult<PlayerProfileDto>> Register([FromBody] RegisterRequest request)
    {
        var profile = await _authService.RegisterAsync(request);
        return StatusCode(StatusCodes.Status201Created, profile);
    }

    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [AllowAnonymous]
    public async Task<ActionResult<PlayerProfileDto>> Login([FromBody] LoginRequest request)
    {
        var player = await _authService.LoginAsync(request);

        var (token, expiresAt) = _tokenService.CreateToken(player);
        AuthCookie.Append(Response, token, expiresAt);
        Response.Headers.CacheControl = "no-store";

        var profile = await _playerService.GetProfileAsync(player.PlayerId);
        return Ok(profile);
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var jti = User.FindFirstValue("jti") ?? Guid.NewGuid().ToString("N");
        _revocation.Revoke(jti, DateTimeOffset.UtcNow.AddMinutes(_tokenService.ExpireMinutes));
        AuthCookie.Delete(Response);
        return Ok(new { message = "Đã đăng xuất thành công" });
    }

    [HttpPost("change-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var playerId = User.GetPlayerId();
        var player = await _authService.ChangePasswordAsync(playerId, request);

        var (token, expiresAt) = _tokenService.CreateToken(player);
        AuthCookie.Append(Response, token, expiresAt);

        var profile = await _playerService.GetProfileAsync(player.PlayerId);
        return Ok(profile);
    }
}

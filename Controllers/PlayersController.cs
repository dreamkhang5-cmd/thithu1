using GuildManagement.DTOs.Player;
using GuildManagement.Exceptions;
using GuildManagement.Extensions;
using GuildManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GuildManagement.Controllers;

[ApiController]
[Route("api/players")]
[Authorize]
[Tags("Players")]
[Produces("application/json")]
public class PlayersController : ControllerBase
{
    private readonly PlayerService _playerService;

    public PlayersController(PlayerService playerService)
    {
        _playerService = playerService;
    }

    /// <summary>Lấy thông tin cá nhân của người chơi đang đăng nhập.</summary>
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PlayerProfileDto>> GetMyProfile()
    {
        var profile = await _playerService.GetProfileAsync(User.GetPlayerId());
        return Ok(profile);
    }
}

using GuildManagement.DTOs.Guild;
using GuildManagement.DTOs.Common;
using GuildManagement.Exceptions;
using GuildManagement.Extensions;
using GuildManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GuildManagement.Controllers;

[ApiController]
[Route("api/guilds")]
[Authorize]
[Tags("Guilds")]
[Produces("application/json")]
public class GuildsController : ControllerBase
{
    private readonly GuildService _guildService;

    public GuildsController(GuildService guildService)
    {
        _guildService = guildService;
    }

    /// <summary>Danh sách guild, có phân trang và tìm theo tên.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<GuildListItemDto>>> GetGuilds(
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        [FromQuery] string? search)
    {
        var result = await _guildService.GetGuildsAsync(page ?? 1, pageSize ?? 10, search);
        return Ok(result);
    }

    /// <summary>Tạo guild. Chỉ Player, Admin bị từ chối.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [Authorize(Policy = "PlayerOnly")]
    public async Task<ActionResult<GuildListItemDto>> CreateGuild([FromBody] CreateGuildRequest request)
    {
        var result = await _guildService.CreateGuildAsync(User.GetPlayerId(), request);
        return Created(string.Empty, result);
    }

    /// <summary>Cập nhật guild (đổi tên, đổi MaxMembers). Chỉ Leader.</summary>
    [HttpPut("my")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [Authorize(Policy = "LeaderOnly")]
    public async Task<ActionResult<GuildListItemDto>> UpdateGuild([FromBody] UpdateGuildRequest request)
    {
        var result = await _guildService.UpdateGuildAsync(User.GetPlayerId(), request);
        return Ok(result);
    }

    /// <summary>Giải tán guild. Chỉ Leader. Leader phải là thành viên duy nhất.</summary>
    [HttpDelete("my")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [Authorize(Policy = "LeaderOnly")]
    public async Task<IActionResult> WithdrawGuild()
    {
        await _guildService.WithdrawGuildAsync(User.GetPlayerId());
        return Ok(new { message = "Bang hội đã được giải tán" });
    }
}

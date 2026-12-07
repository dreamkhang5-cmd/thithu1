using GuildManagement.DTOs.Admin;
using GuildManagement.DTOs.Common;
using GuildManagement.Exceptions;
using GuildManagement.Extensions;
using GuildManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GuildManagement.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = "AdminOnly")]
[Tags("Admin")]
[Produces("application/json")]
public class AdminController : ControllerBase
{
    private readonly AdminService _adminService;

    public AdminController(AdminService adminService)
    {
        _adminService = adminService;
    }

    /// <summary>Xem danh sách Player. Phân trang, tìm theo Username.</summary>
    [HttpGet("players")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<AdminPlayerDto>>> GetPlayers(
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        [FromQuery] string? search)
    {
        var result = await _adminService.GetPlayersAsync(page ?? 1, pageSize ?? 10, search);
        return Ok(result);
    }

    [HttpPost("players/{playerId}/lock")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Lock([FromRoute] int playerId)
    {
        await _adminService.SetPlayerLockedAsync(User.GetPlayerId(), playerId, locked: true);
        return Ok(new { message = "Đã khóa tài khoản thành công" });
    }

    [HttpPost("players/{playerId}/unlock")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unlock([FromRoute] int playerId)
    {
        await _adminService.SetPlayerLockedAsync(User.GetPlayerId(), playerId, locked: false);
        return Ok(new { message = "Đã mở khóa tài khoản thành công" });
    }
}

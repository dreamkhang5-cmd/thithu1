using GuildManagement.Authorization;
using GuildManagement.DTOs.GuildMember;
using GuildManagement.Services;
using GuildManagement.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GuildManagement.Controllers;

[ApiController]
[Route("api/guild-members")]
[Authorize]
[Tags("Guild Members")]
[Produces("application/json")]
public class GuildMembersController : ControllerBase
{
    private readonly GuildMemberService _guildMemberService;

    public GuildMembersController(GuildMemberService guildMemberService)
    {
        _guildMemberService = guildMemberService;
    }

    /// <summary>Xem danh sách thành viên của bang mình. Tất cả rank đều xem được.</summary>
    [HttpGet("me/members")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Authorize(Policy = "GuildMember")]
    public async Task<ActionResult<IReadOnlyList<GuildMemberDto>>> GetMembers()
    {
        var members = await _guildMemberService.GetMembersAsync(User.GetPlayerId());
        return Ok(members);
    }

    /// <summary>Góp vàng. Tất cả thành viên đều góp.</summary>
    [HttpPost("donate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Authorize(Policy = "GuildMember")]
    public async Task<ActionResult<DonateResultDto>> Donate([FromBody] DonateRequest request)
    {
        var result = await _guildMemberService.DonateAsync(User.GetPlayerId(), request);
        return Ok(result);
    }

    /// <summary>Rời bang. Member và Officer được rời.</summary>
    [HttpPost("leave")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Authorize(Policy = "GuildMember")]
    public async Task<IActionResult> Leave()
    {
        await _guildMemberService.LeaveGuildAsync(User.GetPlayerId());
        return Ok(new { message = "Đã rời bang hội thành công" });
    }

    /// <summary>Đuổi thành viên. Leader đuổi Officer/Member; Officer chỉ đuổi Member.</summary>
    [HttpDelete("{playerId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Authorize(Policy = "OfficerOrLeader")]
    public async Task<IActionResult> Kick([FromRoute] int playerId)
    {
        await _guildMemberService.KickMemberAsync(User.GetPlayerId(), playerId);
        return Ok(new { message = "Đã đuổi thành viên thành công" });
    }

    /// <summary>Thăng/giáng chức. Leader thao tác, tối đa 3 Officer.</summary>
    [HttpPut("{playerId}/rank")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [Authorize(Policy = "LeaderOnly")]
    public async Task<IActionResult> UpdateRank([FromRoute] int playerId, [FromBody] UpdateRankRequest request)
    {
        await _guildMemberService.UpdateMemberRankAsync(User.GetPlayerId(), playerId, request);
        return Ok(new { message = "Cập nhật cấp bậc thành công" });
    }

    /// <summary>Nhường Leader cho thành viên khác.</summary>
    [HttpPost("transfer-leader")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Authorize(Policy = "LeaderOnly")]
    public async Task<IActionResult> TransferLeader([FromBody] TransferLeaderRequest request)
    {
        await _guildMemberService.TransferLeaderAsync(User.GetPlayerId(), request);
        return Ok(new { message = "Nhường chức Leader thành công" });
    }
}

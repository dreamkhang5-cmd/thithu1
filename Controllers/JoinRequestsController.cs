using GuildManagement.DTOs.JoinRequest;
using GuildManagement.DTOs.Guild;
using GuildManagement.Exceptions;
using GuildManagement.Extensions;
using GuildManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GuildManagement.Controllers;

[ApiController]
[Route("api/join-requests")]
[Authorize]
[Tags("Join Requests")]
[Produces("application/json")]
public class JoinRequestsController : ControllerBase
{
    private readonly JoinRequestService _joinRequestService;

    public JoinRequestsController(JoinRequestService joinRequestService)
    {
        _joinRequestService = joinRequestService;
    }

    /// <summary>Tạo đơn gia nhập.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [Authorize(Policy = "PlayerOnly")]
    public async Task<ActionResult<JoinRequestDto>> Create([FromBody] CreateJoinRequestRequest request)
    {
        var result = await _joinRequestService.CreateJoinRequestAsync(User.GetPlayerId(), request);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>Xem danh sách đơn của chính mình, mới nhất trước.</summary>
    [HttpGet("my")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<JoinRequestDto>>> GetMyRequests()
    {
        var requests = await _joinRequestService.GetMyRequestsAsync(User.GetPlayerId());
        return Ok(requests);
    }

    /// <summary>Hủy đơn của chính mình khi đang Pending.</summary>
    [HttpPost("{requestId}/cancel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel([FromRoute] int requestId)
    {
        await _joinRequestService.CancelRequestAsync(User.GetPlayerId(), requestId);
        return Ok(new { message = "Đã hủy đơn gia nhập thành công" });
    }

    /// <summary>Xem danh sách đơn Pending gửi tới bang mình. Officer và Leader.</summary>
    [HttpGet("pending")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Authorize(Policy = "OfficerOrLeader")]
    public async Task<ActionResult<IReadOnlyList<JoinRequestDto>>> GetPending()
    {
        var requests = await _joinRequestService.GetPendingRequestsAsync(User.GetPlayerId());
        return Ok(requests);
    }

    /// <summary>Duyệt đơn. Chỉ Officer/Leader của đúng Guild.</summary>
    [HttpPost("{requestId}/accept")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [Authorize(Policy = "OfficerOrLeader")]
    public async Task<IActionResult> Accept([FromRoute] int requestId)
    {
        await _joinRequestService.HandleRequestAsync(User.GetPlayerId(), requestId, approve: true);
        return Ok(new { message = "Đã duyệt đơn thành công" });
    }

    /// <summary>Từ chối đơn. Chỉ Officer/Leader của đúng Guild.</summary>
    [HttpPost("{requestId}/reject")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Authorize(Policy = "OfficerOrLeader")]
    public async Task<IActionResult> Reject([FromRoute] int requestId)
    {
        await _joinRequestService.HandleRequestAsync(User.GetPlayerId(), requestId, approve: false);
        return Ok(new { message = "Đã từ chối đơn thành công" });
    }
}

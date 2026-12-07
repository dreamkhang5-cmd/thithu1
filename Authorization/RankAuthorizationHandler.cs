using System.Security.Claims;
using GuildManagement.Data;
using GuildManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace GuildManagement.Authorization;

/// <summary>
/// Kiểm tra cấp bậc (Leader/Officer/Member) trực tiếp từ bảng GuildMember tại thời điểm gọi API.
/// Nhờ vậy người bị giáng chức hoặc bị đuổi mất quyền ngay lập tức.
/// </summary>
public class RankAuthorizationHandler : AuthorizationHandler<RankRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, RankRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var idValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idValue, out var playerId))
        {
            return;
        }

        if (context.Resource is not HttpContext httpContext)
        {
            return;
        }

        var db = httpContext.RequestServices.GetRequiredService<AppDbContext>();
        var rank = await db.GuildMembers
            .AsNoTracking()
            .Where(m => m.PlayerId == playerId)
            .Select(m => (GuildRank?)m.Rank)
            .FirstOrDefaultAsync();

        if (rank is null)
        {
            return;
        }

        if (rank.Value >= requirement.MinimumRank)
        {
            context.Succeed(requirement);
        }
    }
}

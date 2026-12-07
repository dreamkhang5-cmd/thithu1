using System.Security.Claims;

namespace GuildManagement.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetPlayerId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(value, out var playerId))
        {
            throw new UnauthorizedAccessException("Phiên đăng nhập không hợp lệ");
        }

        return playerId;
    }
}

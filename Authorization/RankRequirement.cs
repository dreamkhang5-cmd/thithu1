using GuildManagement.Models;
using Microsoft.AspNetCore.Authorization;

namespace GuildManagement.Authorization;

public class RankRequirement : IAuthorizationRequirement
{
    public GuildRank MinimumRank { get; }

    public RankRequirement(GuildRank minimumRank)
    {
        MinimumRank = minimumRank;
    }
}

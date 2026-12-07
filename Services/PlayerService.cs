using GuildManagement.Data;
using GuildManagement.DTOs.Player;
using GuildManagement.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace GuildManagement.Services;

public class PlayerService
{
    private readonly AppDbContext _db;

    public PlayerService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PlayerProfileDto> GetProfileAsync(int playerId)
    {
        var player = await _db.Players.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PlayerId == playerId)
            ?? throw new NotFoundException("Không tìm thấy người chơi");

        var membership = await _db.GuildMembers.AsNoTracking()
            .Include(m => m.Guild)
            .FirstOrDefaultAsync(m => m.PlayerId == playerId);

        return new PlayerProfileDto
        {
            PlayerId = player.PlayerId,
            Username = player.Username,
            DisplayName = player.DisplayName,
            Gold = player.Gold,
            Role = player.Role.ToString(),
            GuildName = membership?.Guild.GuildName,
            Rank = membership?.Rank.ToString(),
            ContributedGold = membership?.ContributedGold
        };
    }
}

using GuildManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GuildManagement.Data;

/// <summary>
/// Seed dữ liệu mẫu. Chạy lại nhiều lần không tạo dữ liệu trùng.
/// </summary>
public static class SeedData
{
    public const string DefaultPassword = "Abc@123";

    public static async Task InitializeAsync(AppDbContext db, IPasswordHasher<Player> hasher)
    {
        var now = DateTime.UtcNow;

        await EnsurePlayerAsync(db, hasher, "admin", "Quản trị viên", PlayerRole.Admin, 1000, now);
        for (var i = 1; i <= 12; i++)
        {
            var username = $"player{i:00}";
            await EnsurePlayerAsync(db, hasher, username, $"Người chơi {i:00}", PlayerRole.Player, 1000, now);
        }

        await db.SaveChangesAsync();

        var guild1 = await EnsureGuildAsync(db, "Rồng Lửa", 20, 1200, now);
        var guild2 = await EnsureGuildAsync(db, "Bóng Đêm", 15, 800, now);

        var players = await db.Players.ToDictionaryAsync(p => p.Username, p => p);

        await EnsureMemberAsync(db, players["player01"].PlayerId, guild1.GuildId, GuildRank.Leader, 0, now);
        await EnsureMemberAsync(db, players["player02"].PlayerId, guild1.GuildId, GuildRank.Officer, 300, now);
        await EnsureMemberAsync(db, players["player03"].PlayerId, guild1.GuildId, GuildRank.Member, 150, now);

        await EnsureMemberAsync(db, players["player04"].PlayerId, guild2.GuildId, GuildRank.Leader, 0, now);
        await EnsureMemberAsync(db, players["player05"].PlayerId, guild2.GuildId, GuildRank.Officer, 250, now);
        await EnsureMemberAsync(db, players["player06"].PlayerId, guild2.GuildId, GuildRank.Member, 100, now);

        await EnsureJoinRequestAsync(db, players["player10"].PlayerId, guild1.GuildId,
            JoinRequestStatus.Pending, now, null);
        await EnsureJoinRequestAsync(db, players["player03"].PlayerId, guild1.GuildId,
            JoinRequestStatus.Accepted, now, now);
        await EnsureJoinRequestAsync(db, players["player11"].PlayerId, guild2.GuildId,
            JoinRequestStatus.Rejected, now, now);
    }

    private static async Task EnsurePlayerAsync(AppDbContext db, IPasswordHasher<Player> hasher,
        string username, string displayName, PlayerRole role, int gold, DateTime createdAt)
    {
        if (await db.Players.AnyAsync(p => p.Username == username))
        {
            return;
        }

        var player = new Player
        {
            Username = username,
            DisplayName = displayName,
            Gold = gold,
            Role = role,
            IsLocked = false
        };
        player.PasswordHash = hasher.HashPassword(player, DefaultPassword);
        db.Players.Add(player);
    }

    private static async Task<Guild> EnsureGuildAsync(AppDbContext db, string name, int maxMembers, int treasury, DateTime createdAt)
    {
        var guild = await db.Guilds.FirstOrDefaultAsync(g => g.GuildName == name);
        if (guild != null)
        {
            return guild;
        }

        guild = new Guild
        {
            GuildName = name,
            MaxMembers = maxMembers,
            Treasury = treasury,
            CreatedAt = createdAt
        };
        db.Guilds.Add(guild);
        await db.SaveChangesAsync();
        return guild;
    }

    private static async Task EnsureMemberAsync(AppDbContext db, int playerId, int guildId,
        GuildRank rank, int contributedGold, DateTime joinedAt)
    {
        if (await db.GuildMembers.AnyAsync(m => m.PlayerId == playerId))
        {
            return;
        }

        db.GuildMembers.Add(new GuildMember
        {
            PlayerId = playerId,
            GuildId = guildId,
            Rank = rank,
            ContributedGold = contributedGold,
            JoinedAt = joinedAt
        });
        await db.SaveChangesAsync();
    }

    private static async Task EnsureJoinRequestAsync(AppDbContext db, int playerId, int guildId,
        JoinRequestStatus status, DateTime createdAt, DateTime? handledAt)
    {
        var exists = await db.JoinRequests.AnyAsync(r =>
            r.PlayerId == playerId && r.GuildId == guildId && r.Status == status);
        if (exists)
        {
            return;
        }

        db.JoinRequests.Add(new JoinRequest
        {
            PlayerId = playerId,
            GuildId = guildId,
            Status = status,
            CreatedAt = createdAt,
            HandledAt = handledAt
        });
        await db.SaveChangesAsync();
    }
}

using GuildManagement.Data;
using GuildManagement.DTOs.Guild;
using GuildManagement.DTOs.GuildMember;
using GuildManagement.Exceptions;
using GuildManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace GuildManagement.Services;

public class GuildMemberService
{
    private readonly AppDbContext _db;

    public GuildMemberService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<GuildMemberDto>> GetMembersAsync(int playerId)
    {
        var membership = await _db.GuildMembers.AsNoTracking()
            .FirstOrDefaultAsync(m => m.PlayerId == playerId);
        if (membership is null)
        {
            throw new NotFoundException("Bạn chưa thuộc bang hội nào");
        }

        var members = await _db.GuildMembers.AsNoTracking()
            .Where(m => m.GuildId == membership.GuildId)
            .Select(m => new GuildMemberDto
            {
                PlayerId = m.PlayerId,
                Username = m.Player.Username,
                DisplayName = m.Player.DisplayName,
                Rank = m.Rank.ToString(),
                ContributedGold = m.ContributedGold,
                JoinedAt = m.JoinedAt
            })
            .ToListAsync();

        var rankOrder = new Dictionary<string, int>
        {
            [GuildRank.Leader.ToString()] = 0,
            [GuildRank.Officer.ToString()] = 1,
            [GuildRank.Member.ToString()] = 2
        };

        return members
            .OrderBy(m => rankOrder.GetValueOrDefault(m.Rank, 99))
            .ThenByDescending(m => m.ContributedGold)
            .ToList();
    }

    public async Task<DonateResultDto> DonateAsync(int playerId, DonateRequest request)
    {
        if (request.Amount <= 0)
        {
            throw new BadRequestException("Số vàng góp phải lớn hơn 0");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var guildId = await _db.GuildMembers.AsNoTracking()
            .Where(m => m.PlayerId == playerId)
            .Select(m => (int?)m.GuildId)
            .FirstOrDefaultAsync();

        if (guildId is null)
        {
            throw new NotFoundException("Bạn chưa thuộc bang hội nào");
        }

        var guild = await LockGuildAsync(guildId.Value);
        var player = await LockPlayerAsync(playerId);
        var member = await LockMemberAsync(playerId);

        if (player is null || member is null)
        {
            throw new NotFoundException("Không tìm thấy người chơi");
        }

        if (player.Gold < request.Amount)
        {
            throw new BadRequestException("Bạn không đủ Gold để góp");
        }

        player.Gold -= request.Amount;
        guild!.Treasury += request.Amount;
        member.ContributedGold += request.Amount;

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return new DonateResultDto
        {
            Gold = player.Gold,
            Treasury = guild.Treasury,
            ContributedGold = member.ContributedGold
        };
    }

    public async Task LeaveGuildAsync(int playerId)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var membership = await _db.GuildMembers.AsNoTracking()
            .FirstOrDefaultAsync(m => m.PlayerId == playerId)
            ?? throw new NotFoundException("Bạn chưa thuộc bang hội nào");

        var guild = await LockGuildAsync(membership.GuildId);
        var member = await LockMemberAsync(playerId);
        if (member is null)
        {
            throw new NotFoundException("Không tìm thấy thành viên trong bang hội này");
        }

        if (member.Rank == GuildRank.Leader)
        {
            throw new ConflictException("Leader không thể rời bang hội. Hãy dùng chức năng giải tán bang hội.");
        }

        _db.GuildMembers.Remove(member!);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task KickMemberAsync(int callerId, int targetPlayerId)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var callerMembership = await _db.GuildMembers.AsNoTracking()
            .FirstOrDefaultAsync(m => m.PlayerId == callerId)
            ?? throw new ForbiddenException("Bạn không thuộc bang hội nào");

        var guild = await LockGuildAsync(callerMembership.GuildId);
        var caller = await LockMemberAsync(callerId);
        var target = await LockMemberAsync(targetPlayerId);

        if (callerId == targetPlayerId)
        {
            throw new BadRequestException("Không thể đuổi thành viên chính mình");
        }

        if (target is null || target.GuildId != guild!.GuildId)
        {
            throw new NotFoundException("Không tìm thấy thành viên trong bang hội này");
        }

        if (caller is null)
        {
            throw new NotFoundException("Không tìm thấy thành viên trong bang hội này");
        }

        if (caller.Rank == GuildRank.Officer && target.Rank != GuildRank.Member)
        {
            throw new ForbiddenException("Officer chỉ có thể đuổi Member");
        }

        if (target.Rank >= caller.Rank)
        {
            throw new ForbiddenException("Không thể đuổi thành viên có cấp bậc ngang hoặc cao hơn");
        }

        _db.GuildMembers.Remove(target!);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task UpdateMemberRankAsync(int callerId, int targetPlayerId, UpdateRankRequest request)
    {
        var newRank = request.Rank == "Officer" ? GuildRank.Officer : GuildRank.Member;

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var callerMembership = await _db.GuildMembers.AsNoTracking()
            .FirstOrDefaultAsync(m => m.PlayerId == callerId)
            ?? throw new ForbiddenException("Bạn không thuộc bang hội nào");

        var guild = await LockGuildAsync(callerMembership.GuildId);
        var caller = await LockMemberAsync(callerId);
        if (caller is null || caller.Rank != GuildRank.Leader)
        {
            throw new ForbiddenException("Chỉ có Leader mới được thăng/giáng chức");
        }

        if (targetPlayerId == callerId)
        {
            throw new BadRequestException("Không thể thao tác trên chính mình");
        }

        var target = await LockMemberAsync(targetPlayerId);
        if (target is null || target.GuildId != guild!.GuildId)
        {
            throw new NotFoundException("Không tìm thấy thành viên trong bang hội này");
        }

        if (target.Rank == newRank)
        {
            throw new ConflictException("Thành viên đã ở cấp bậc này");
        }

        if (newRank == GuildRank.Officer)
        {
            var officerCount = await _db.GuildMembers.CountAsync(m => m.GuildId == guild.GuildId && m.Rank == GuildRank.Officer);
            if (officerCount >= 3)
            {
                throw new ConflictException("Bang hội đã có tối đa 3 Officer");
            }
        }

        target.Rank = newRank;
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task TransferLeaderAsync(int callerId, TransferLeaderRequest request)
    {
        if (request.PlayerId == callerId)
        {
            throw new BadRequestException("Không thể tự nhường chức Leader cho chính mình");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var callerMembership = await _db.GuildMembers.AsNoTracking()
            .FirstOrDefaultAsync(m => m.PlayerId == callerId)
            ?? throw new ForbiddenException("Bạn không thuộc bang hội nào");

        var guild = await LockGuildAsync(callerMembership.GuildId);
        var firstId = Math.Min(callerId, request.PlayerId);
        var secondId = Math.Max(callerId, request.PlayerId);
        var firstMember = await LockMemberAsync(firstId);
        var secondMember = await LockMemberAsync(secondId);

        var callerMember = callerId == firstId ? firstMember : secondMember;
        var targetMember = callerId == firstId ? secondMember : firstMember;

        if (callerMember is null || callerMember.Rank != GuildRank.Leader)
        {
            throw new ForbiddenException("Chỉ có Leader mới được nhường chức Leader");
        }

        if (targetMember is null || targetMember.GuildId != guild!.GuildId)
        {
            throw new NotFoundException("Không tìm thấy thành viên trong bang hội này");
        }

        callerMember.Rank = GuildRank.Member;
        targetMember.Rank = GuildRank.Leader;
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private Task<Guild?> LockGuildAsync(int guildId)
    {
        return _db.Guilds.FromSqlInterpolated($"SELECT * FROM `Guild` WHERE `GuildId` = {guildId} FOR UPDATE").SingleOrDefaultAsync();
    }

    private Task<Player?> LockPlayerAsync(int playerId)
    {
        return _db.Players.FromSqlInterpolated($"SELECT * FROM `Player` WHERE `PlayerId` = {playerId} FOR UPDATE").SingleOrDefaultAsync();
    }

    private Task<GuildMember?> LockMemberAsync(int playerId)
    {
        return _db.GuildMembers.FromSqlInterpolated($"SELECT * FROM `GuildMember` WHERE `PlayerId` = {playerId} FOR UPDATE").SingleOrDefaultAsync();
    }
}

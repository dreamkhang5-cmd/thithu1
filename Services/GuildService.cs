using GuildManagement.Data;
using GuildManagement.DTOs.Common;
using GuildManagement.DTOs.Guild;
using GuildManagement.Exceptions;
using GuildManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace GuildManagement.Services;

public class GuildService
{
    private const int CreateGuildFee = 500;
    private const int MinMaxMembers = 10;
    private const int MaxMaxMembers = 50;

    private readonly AppDbContext _db;

    public GuildService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<GuildListItemDto>> GetGuildsAsync(int page, int pageSize, string? search)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize < 1 ? 10 : pageSize > 20 ? 20 : pageSize;

        var query = _db.Guilds.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(g => g.GuildName.Contains(search.Trim()));
        }

        var totalItems = await query.CountAsync();
        var items = await query
            .OrderBy(g => g.GuildName)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .Select(g => new GuildListItemDto
            {
                GuildId = g.GuildId,
                GuildName = g.GuildName,
                LeaderName = g.Members
                    .Where(m => m.Rank == GuildRank.Leader)
                    .Select(m => m.Player.DisplayName)
                    .FirstOrDefault() ?? string.Empty,
                MemberCount = g.Members.Count,
                MaxMembers = g.MaxMembers,
                Treasury = g.Treasury
            })
            .ToListAsync();

        return new PagedResult<GuildListItemDto>
        {
            Items = items,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)normalizedPageSize),
            Page = normalizedPage,
            PageSize = normalizedPageSize
        };
    }

    public async Task<GuildListItemDto> CreateGuildAsync(int playerId, CreateGuildRequest request)
    {
        var name = request.GuildName.Trim();
        if (name.Length == 0)
        {
            throw new BadRequestException("Tên bang hội không được để trống");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var player = await LockPlayerAsync(playerId)
            ?? throw new NotFoundException("Không tìm thấy người chơi");

        if (player.Role != PlayerRole.Player)
        {
            throw new ForbiddenException("Admin không được tham gia bang hội");
        }

        if (await _db.GuildMembers.AnyAsync(m => m.PlayerId == playerId))
        {
            throw new ConflictException("Bạn đã thuộc một bang hội");
        }

        if (player.Gold < CreateGuildFee)
        {
            throw new BadRequestException($"Bạn không đủ {CreateGuildFee} Gold để tạo bang hội");
        }

        if (await _db.Guilds.AnyAsync(g => g.GuildName == name))
        {
            throw new ConflictException("Tên bang hội đã tồn tại");
        }

        player.Gold -= CreateGuildFee;
        var guild = new Guild
        {
            GuildName = name,
            MaxMembers = 10,
            Treasury = 0,
            CreatedAt = DateTime.UtcNow
        };
        _db.Guilds.Add(guild);
        await _db.SaveChangesAsync();

        _db.GuildMembers.Add(new GuildMember
        {
            PlayerId = playerId,
            GuildId = guild.GuildId,
            Rank = GuildRank.Leader,
            ContributedGold = 0,
            JoinedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        await transaction.CommitAsync();

        return new GuildListItemDto
        {
            GuildId = guild.GuildId,
            GuildName = guild.GuildName,
            LeaderName = player.DisplayName,
            MemberCount = 1,
            MaxMembers = guild.MaxMembers,
            Treasury = guild.Treasury
        };
    }

    public async Task<GuildListItemDto> UpdateGuildAsync(int playerId, UpdateGuildRequest request)
    {
        if (request.GuildName is null && request.MaxMembers is null)
        {
            throw new BadRequestException("Không có dữ liệu cập nhật");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var membership = await _db.GuildMembers.AsNoTracking()
            .FirstOrDefaultAsync(m => m.PlayerId == playerId)
            ?? throw new ForbiddenException("Bạn không phải Leader của bang hội nào");

        var guild = await LockGuildAsync(membership.GuildId) ?? throw new NotFoundException("Không tìm thấy bang hội");
        var member = await LockMemberAsync(playerId);
        if (member is null || member.Rank != GuildRank.Leader)
        {
            throw new ForbiddenException("Chỉ có Leader mới được cập nhật bang hội");
        }

        if (request.GuildName is not null)
        {
            var name = request.GuildName.Trim();
            if (name.Length == 0)
            {
                throw new BadRequestException("Tên bang hội không được để trống");
            }

            if (name != guild!.GuildName)
            {
                if (await _db.Guilds.AnyAsync(g => g.GuildId != guild.GuildId && g.GuildName == name))
                {
                    throw new ConflictException("Tên bang hội đã tồn tại");
                }

                guild.GuildName = name;
            }
        }

        if (request.MaxMembers.HasValue)
        {
            var memberCount = await _db.GuildMembers.CountAsync(m => m.GuildId == guild!.GuildId);
            if (request.MaxMembers.Value < memberCount)
            {
                throw new ConflictException($"Số thành viên tối đa không được nhỏ hơn số thành viên hiện tại ({memberCount})");
            }

            if (request.MaxMembers.Value < MinMaxMembers || request.MaxMembers.Value > MaxMaxMembers)
            {
                throw new BadRequestException($"Số thành viên tối đa phải từ {MinMaxMembers} đến {MaxMaxMembers}");
            }

            guild.MaxMembers = request.MaxMembers.Value;
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        var leaderName = await _db.GuildMembers
            .Where(m => m.GuildId == guild!.GuildId && m.Rank == GuildRank.Leader)
            .Select(m => m.Player.DisplayName)
            .FirstOrDefaultAsync();

        return new GuildListItemDto
        {
            GuildId = guild.GuildId,
            GuildName = guild.GuildName,
            LeaderName = leaderName ?? string.Empty,
            MemberCount = await _db.GuildMembers.CountAsync(m => m.GuildId == guild.GuildId),
            MaxMembers = guild.MaxMembers,
            Treasury = guild.Treasury
        };
    }

    public async Task WithdrawGuildAsync(int playerId)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var membership = await _db.GuildMembers.AsNoTracking()
            .FirstOrDefaultAsync(m => m.PlayerId == playerId)
            ?? throw new NotFoundException("Bạn chưa thuộc bang hội nào");

        var guild = await LockGuildAsync(membership.GuildId);
        var member = await LockMemberAsync(playerId);
        if (member is null || member.Rank != GuildRank.Leader)
        {
            throw new ForbiddenException("Chỉ có Leader mới được giải tán bang hội");
        }

        var memberCount = await _db.GuildMembers.CountAsync(m => m.GuildId == guild!.GuildId);
        if (memberCount > 1)
        {
            throw new ConflictException("Chỉ có thể giải tán khi bang hội chỉ còn một mình Leader");
        }

        var leader = await LockPlayerAsync(playerId)
            ?? throw new NotFoundException("Không tìm thấy người chơi");
        leader.Gold += guild!.Treasury;
        guild.Treasury = 0;

        var pendingRequests = await _db.JoinRequests
            .Where(r => r.GuildId == guild.GuildId && r.Status == JoinRequestStatus.Pending)
            .ToListAsync();

        var now = DateTime.UtcNow;
        foreach (var pending in pendingRequests)
        {
            pending.Status = JoinRequestStatus.Rejected;
            pending.HandledAt = now;
        }

        _db.GuildMembers.Remove(member);
        await _db.SaveChangesAsync();

        _db.Guilds.Remove(guild);
        await _db.SaveChangesAsync();

        await transaction.CommitAsync();
    }

    private Task<Guild?> LockGuildAsync(int guildId)
    {
        return _db.Guilds
            .FromSqlInterpolated($"SELECT * FROM `Guild` WHERE `GuildId` = {guildId} FOR UPDATE")
            .SingleOrDefaultAsync();
    }

    private Task<Player?> LockPlayerAsync(int playerId)
    {
        return _db.Players
            .FromSqlInterpolated($"SELECT * FROM `Player` WHERE `PlayerId` = {playerId} FOR UPDATE")
            .SingleOrDefaultAsync();
    }

    private Task<GuildMember?> LockMemberAsync(int playerId)
    {
        return _db.GuildMembers
            .FromSqlInterpolated($"SELECT * FROM `GuildMember` WHERE `PlayerId` = {playerId} FOR UPDATE")
            .SingleOrDefaultAsync();
    }
}

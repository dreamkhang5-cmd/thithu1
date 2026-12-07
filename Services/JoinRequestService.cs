using GuildManagement.Data;
using GuildManagement.DTOs.Common;
using GuildManagement.DTOs.Guild;
using GuildManagement.DTOs.JoinRequest;
using GuildManagement.Exceptions;
using GuildManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace GuildManagement.Services;

public class JoinRequestService
{
    private readonly AppDbContext _db;

    public JoinRequestService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<JoinRequestDto> CreateJoinRequestAsync(int playerId, CreateJoinRequestRequest request)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var guild = await _db.Guilds.AsNoTracking()
            .FirstOrDefaultAsync(g => g.GuildId == request.GuildId)
            ?? throw new NotFoundException("Không tìm thấy bang hội");

        _ = await LockGuildAsync(guild.GuildId);
        var player = await LockPlayerAsync(playerId);

        if (player is null)
        {
            throw new NotFoundException("Không tìm thấy người chơi");
        }

        if (player.Role != PlayerRole.Player)
        {
            throw new ForbiddenException("Admin không được tham gia bang hội");
        }

        if (await _db.GuildMembers.AnyAsync(m => m.PlayerId == playerId))
        {
            throw new ConflictException("Bạn đã thuộc một bang hội");
        }

        if (await _db.JoinRequests.AnyAsync(r => r.PlayerId == playerId && r.Status == JoinRequestStatus.Pending))
        {
            throw new ConflictException("Bạn đã có một đơn đang chờ duyệt");
        }

        var memberCount = await _db.GuildMembers.CountAsync(m => m.GuildId == guild.GuildId);
        if (memberCount >= guild.MaxMembers)
        {
            throw new ConflictException("Bang hội đã đủ thành viên");
        }

        var joinRequest = new JoinRequest
        {
            PlayerId = playerId,
            GuildId = guild.GuildId,
            Status = JoinRequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        _db.JoinRequests.Add(joinRequest);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return new JoinRequestDto
        {
            RequestId = joinRequest.RequestId,
            PlayerId = player.PlayerId,
            Username = player.Username,
            DisplayName = player.DisplayName,
            GuildId = guild.GuildId,
            GuildName = guild.GuildName,
            Status = joinRequest.Status.ToString(),
            CreatedAt = joinRequest.CreatedAt,
            HandledAt = joinRequest.HandledAt
        };
    }

    public async Task<IReadOnlyList<JoinRequestDto>> GetMyRequestsAsync(int playerId)
    {
        var requests = await _db.JoinRequests.AsNoTracking()
            .Where(r => r.PlayerId == playerId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new JoinRequestDto
            {
                RequestId = r.RequestId,
                PlayerId = r.PlayerId,
                Username = r.Player.Username,
                DisplayName = r.Player.DisplayName,
                GuildId = r.GuildId,
                GuildName = r.Guild == null ? null : r.Guild.GuildName,
                Status = r.Status.ToString(),
                CreatedAt = r.CreatedAt,
                HandledAt = r.HandledAt
            })
            .ToListAsync();

        return requests;
    }

    public async Task CancelRequestAsync(int playerId, int requestId)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var request = await LockJoinRequestAsync(requestId);
        if (request is null)
        {
            throw new NotFoundException("Không tìm thấy đơn");
        }

        if (request.PlayerId != playerId)
        {
            throw new NotFoundException("Không tìm thấy đơn");
        }

        if (request.Status != JoinRequestStatus.Pending)
        {
            throw new ConflictException("Đơn không còn ở trạng thái chờ");
        }

        request.Status = JoinRequestStatus.Cancelled;
        request.HandledAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<JoinRequestDto>> GetPendingRequestsAsync(int playerId)
    {
        var membership = await _db.GuildMembers.AsNoTracking()
            .FirstOrDefaultAsync(m => m.PlayerId == playerId);
        if (membership is null || membership.Rank < GuildRank.Officer)
        {
            throw new ForbiddenException("Chỉ Officer hoặc Leader mới xem được đơn Pending");
        }

        var requests = await _db.JoinRequests.AsNoTracking()
            .Where(r => r.GuildId == membership.GuildId && r.Status == JoinRequestStatus.Pending)
            .OrderBy(r => r.CreatedAt)
            .Select(r => new JoinRequestDto
            {
                RequestId = r.RequestId,
                PlayerId = r.PlayerId,
                Username = r.Player.Username,
                DisplayName = r.Player.DisplayName,
                GuildId = r.GuildId,
                GuildName = r.Guild == null ? null : r.Guild.GuildName,
                Status = r.Status.ToString(),
                CreatedAt = r.CreatedAt,
                HandledAt = r.HandledAt
            })
            .ToListAsync();

        return requests;
    }

    public async Task HandleRequestAsync(int callerId, int requestId, bool approve)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var info = await _db.JoinRequests.AsNoTracking()
            .Where(r => r.RequestId == requestId)
            .Select(r => new { r.GuildId, r.PlayerId, r.Status })
            .FirstOrDefaultAsync();

        if (info is null)
        {
            throw new NotFoundException("Không tìm thấy đơn");
        }

        if (info.GuildId is null)
        {
            throw new ConflictException("Bang hội của đơn đã giải tán");
        }

        var guildId = info.GuildId.Value;
        var guild = await LockGuildAsync(guildId);

        var callerMembership = await _db.GuildMembers.AsNoTracking()
            .FirstOrDefaultAsync(m => m.PlayerId == callerId);
        if (callerMembership is null || callerMembership.GuildId != guildId)
        {
            throw new ForbiddenException("Bạn không thuộc bang hội của đơn này");
        }

        var caller = await LockMemberAsync(callerId);
        if (caller is null || caller.Rank < GuildRank.Officer)
        {
            throw new ForbiddenException("Chỉ Officer hoặc Leader mới xử lý đơn được gửi");
        }

        var joinRequest = await LockJoinRequestAsync(requestId);
        if (joinRequest is null)
        {
            throw new NotFoundException("Không tìm thấy đơn");
        }

        if (joinRequest.Status != JoinRequestStatus.Pending)
        {
            throw new ConflictException("Đơn không còn ở trạng thái chờ");
        }

        var senderPlayer = await LockPlayerAsync(joinRequest.PlayerId);
        if (senderPlayer is null)
        {
            throw new NotFoundException("Không tìm thấy người chơi");
        }

        if (await _db.GuildMembers.AnyAsync(m => m.PlayerId == joinRequest.PlayerId))
        {
            throw new ConflictException("Người chơi đã có bang hội");
        }

        if (approve)
        {
            var memberCount = await _db.GuildMembers.CountAsync(m => m.GuildId == guildId);
            if (memberCount >= guild!.MaxMembers)
            {
                throw new ConflictException("Bang hội đã đủ thành viên");
            }

            joinRequest.Status = JoinRequestStatus.Accepted;
            joinRequest.HandledAt = DateTime.UtcNow;
            _db.GuildMembers.Add(new GuildMember
            {
                PlayerId = joinRequest.PlayerId,
                GuildId = guildId,
                Rank = GuildRank.Member,
                ContributedGold = 0,
                JoinedAt = DateTime.UtcNow
            });
        }
        else
        {
            joinRequest.Status = JoinRequestStatus.Rejected;
            joinRequest.HandledAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private Task<Guild?> LockGuildAsync(int guildId)
    {
        return _db.Guilds.FromSqlInterpolated($"SELECT * FROM `Guild` WHERE `GuildId` = {guildId} FOR UPDATE").SingleOrDefaultAsync();
    }

    private Task<GuildMember?> LockMemberAsync(int playerId)
    {
        return _db.GuildMembers.FromSqlInterpolated($"SELECT * FROM `GuildMember` WHERE `PlayerId` = {playerId} FOR UPDATE").SingleOrDefaultAsync();
    }

    private Task<Player?> LockPlayerAsync(int playerId)
    {
        return _db.Players.FromSqlInterpolated($"SELECT * FROM `Player` WHERE `PlayerId` = {playerId} FOR UPDATE").SingleOrDefaultAsync();
    }

    private Task<JoinRequest> LockJoinRequestAsync(int requestId)
    {
        return _db.JoinRequests.FromSqlInterpolated($"SELECT * FROM `JoinRequest` WHERE `RequestId` = {requestId} FOR UPDATE").SingleAsync();
    }
}

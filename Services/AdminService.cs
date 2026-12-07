using GuildManagement.Data;
using GuildManagement.DTOs.Admin;
using GuildManagement.DTOs.Common;
using GuildManagement.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace GuildManagement.Services;

public class AdminService
{
    private readonly AppDbContext _db;

    public AdminService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<AdminPlayerDto>> GetPlayersAsync(int page, int pageSize, string? search)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedPageSize = pageSize < 1 ? 10 : pageSize > 20 ? 20 : pageSize;

        var query = _db.Players.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p => p.Username.Contains(search.Trim()));
        }

        var totalItems = await query.CountAsync();
        var items = await query
            .OrderBy(p => p.Username)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .Select(p => new AdminPlayerDto
            {
                PlayerId = p.PlayerId,
                Username = p.Username,
                DisplayName = p.DisplayName,
                Gold = p.Gold,
                Role = p.Role.ToString(),
                IsLocked = p.IsLocked,
                GuildName = p.GuildMember == null ? null : p.GuildMember.Guild.GuildName
            })
            .ToListAsync();

        return new PagedResult<AdminPlayerDto>
        {
            Items = items,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)normalizedPageSize),
            Page = normalizedPage,
            PageSize = normalizedPageSize
        };
    }

    public async Task SetPlayerLockedAsync(int adminPlayerId, int targetPlayerId, bool locked)
    {
        var admin = await _db.Players.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PlayerId == adminPlayerId);
        if (admin is null)
        {
            throw new NotFoundException("Không tìm thấy người chơi");
        }

        if (admin.Role != Models.PlayerRole.Admin)
        {
            throw new ForbiddenException("Chỉ Admin mới được khóa hoặc mở khóa tài khoản");
        }

        var target = await _db.Players.FirstOrDefaultAsync(p => p.PlayerId == targetPlayerId);
        if (target is null)
        {
            throw new NotFoundException("Không tìm thấy người chơi");
        }

        if (target.Role == Models.PlayerRole.Admin)
        {
            throw new BadRequestException("Không thể khóa hoặc mở khóa tài khoản Admin");
        }

        target.IsLocked = locked;
        await _db.SaveChangesAsync();
    }
}

using GuildManagement.Data;
using GuildManagement.DTOs.Auth;
using GuildManagement.DTOs.Player;
using GuildManagement.Exceptions;
using GuildManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GuildManagement.Services;

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<Player> _hasher;

    public AuthService(AppDbContext db, IPasswordHasher<Player> hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task<PlayerProfileDto> RegisterAsync(RegisterRequest request)
    {
        var username = request.Username.Trim();
        var displayName = request.DisplayName.Trim();

        if (await _db.Players.AnyAsync(p => p.Username == username))
        {
            throw new ConflictException("Tên đăng nhập đã tồn tại");
        }

        var player = new Player
        {
            Username = username,
            DisplayName = displayName,
            Gold = 1000,
            Role = PlayerRole.Player,
            IsLocked = false
        };
        player.PasswordHash = _hasher.HashPassword(player, request.Password);

        _db.Players.Add(player);
        await _db.SaveChangesAsync();

        return new PlayerProfileDto
        {
            PlayerId = player.PlayerId,
            Username = player.Username,
            DisplayName = player.DisplayName,
            Gold = player.Gold,
            Role = player.Role.ToString()
        };
    }

    public async Task<Player> LoginAsync(LoginRequest request)
    {
        var username = request.Username.Trim();
        var player = await _db.Players.FirstOrDefaultAsync(p => p.Username == username);
        if (player is null)
        {
            throw new UnauthorizedException("Tên đăng nhập hoặc mật khẩu không đúng");
        }

        var verification = _hasher.VerifyHashedPassword(player, player.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedException("Tên đăng nhập hoặc mật khẩu không đúng");
        }

        if (player.IsLocked)
        {
            throw new UnauthorizedException("Tài khoản đã bị khóa");
        }

        return player;
    }

    /// <summary>Đổi mật khẩu và trả về Player đã cập nhật để controller cấp cookie mới cho phiên hiện tại.</summary>
    public async Task<Player> ChangePasswordAsync(int playerId, ChangePasswordRequest request)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var player = await _db.Players
            .FromSqlInterpolated($"SELECT * FROM `Player` WHERE `PlayerId` = {playerId} FOR UPDATE")
            .SingleOrDefaultAsync()
            ?? throw new NotFoundException("Không tìm thấy người chơi");

        var verification = _hasher.VerifyHashedPassword(player, player.PasswordHash, request.CurrentPassword);
        if (verification == PasswordVerificationResult.Failed)
        {
            throw new BadRequestException("Mật khẩu hiện tại không đúng");
        }

        if (request.NewPassword == request.CurrentPassword)
        {
            throw new BadRequestException("Mật khẩu mới phải khác mật khẩu hiện tại");
        }

        player.PasswordHash = _hasher.HashPassword(player, request.NewPassword);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return player;
    }
}

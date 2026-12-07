using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using GuildManagement.Models;
using Microsoft.IdentityModel.Tokens;

namespace GuildManagement.Services;

public class TokenService
{
    private readonly IConfiguration _configuration;

    public TokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public int ExpireMinutes =>
        int.TryParse(_configuration["Jwt:ExpireMinutes"], out var minutes) && minutes > 0 ? minutes : 60;

    public (string Token, DateTimeOffset ExpiresAt) CreateToken(Player player)
    {
        var key = _configuration["Jwt:Key"]
                  ?? throw new InvalidOperationException("Thiếu cấu hình Jwt:Key");
        if (key.Length < 32)
        {
            throw new InvalidOperationException("Jwt:Key phải dài tối thiểu 32 ký tự");
        }

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, player.PlayerId.ToString()),
            new(ClaimTypes.NameIdentifier, player.PlayerId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(ClaimTypes.Role, player.Role.ToString()),
            new(ClaimTypes.Name, player.Username),
            new("stamp", ComputeStamp(player.PasswordHash))
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);

        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(ExpireMinutes);
        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    /// <summary>Security stamp = SHA-256 của PasswordHash. Đổi mật khẩu làm stamp đổi, token cũ mất hiệu lực.</summary>
    public static string ComputeStamp(string passwordHash)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(passwordHash));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}

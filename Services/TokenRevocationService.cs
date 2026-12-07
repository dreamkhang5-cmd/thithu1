using System.Collections.Concurrent;

namespace GuildManagement.Services;

/// <summary>
/// Danh sách jti đã bị thu hồi (đăng xuất). Lưu trong bộ nhớ, mỗi mục tự hết hạn theo token.
/// Hạn chế: khởi động lại server sẽ mất danh sách này (xem README).
/// </summary>
public class TokenRevocationService
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> _revoked = new();

    public void Revoke(string jti, DateTimeOffset tokenExpiresAt)
    {
        if (string.IsNullOrWhiteSpace(jti))
        {
            return;
        }

        Cleanup();
        _revoked[jti] = tokenExpiresAt;
    }

    public bool IsRevoked(string jti)
    {
        if (string.IsNullOrWhiteSpace(jti))
        {
            return false;
        }

        if (!_revoked.TryGetValue(jti, out var expiresAt))
        {
            return false;
        }

        if (expiresAt <= DateTimeOffset.UtcNow)
        {
            _revoked.TryRemove(jti, out _);
            return false;
        }

        return true;
    }

    private void Cleanup()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var pair in _revoked)
        {
            if (pair.Value <= now)
            {
                _revoked.TryRemove(pair.Key, out _);
            }
        }
    }
}

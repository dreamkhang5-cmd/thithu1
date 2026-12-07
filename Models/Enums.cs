namespace GuildManagement.Models;

/// <summary>Vai trò tài khoản. Lưu dạng chuỗi trong cột Role.</summary>
public enum PlayerRole
{
    Player = 0,
    Admin = 1
}

/// <summary>Cấp bậc trong bang hội. Thứ tự dùng để so sánh quyền: Member &lt; Officer &lt; Leader.</summary>
public enum GuildRank
{
    Member = 0,
    Officer = 1,
    Leader = 2
}

/// <summary>Trạng thái đơn gia nhập bang hội.</summary>
public enum JoinRequestStatus
{
    Pending = 0,
    Accepted = 1,
    Rejected = 2,
    Cancelled = 3
}

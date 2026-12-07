using System.ComponentModel.DataAnnotations;

namespace GuildManagement.DTOs.JoinRequest;

public class JoinRequestDto
{
    public int RequestId { get; set; }
    public int PlayerId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int? GuildId { get; set; }
    public string? GuildName { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? HandledAt { get; set; }
}

public class CreateJoinRequestRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "GuildId không hợp lệ")]
    public int GuildId { get; set; }
}

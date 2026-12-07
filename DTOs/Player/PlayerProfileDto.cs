namespace GuildManagement.DTOs.Player;

public class PlayerProfileDto
{
    public int PlayerId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int Gold { get; set; }
    public string Role { get; set; } = string.Empty;
    public string? GuildName { get; set; }
    public string? Rank { get; set; }
    public int? ContributedGold { get; set; }
}

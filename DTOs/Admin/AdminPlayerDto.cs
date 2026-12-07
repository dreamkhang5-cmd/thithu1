namespace GuildManagement.DTOs.Admin;

public class AdminPlayerDto
{
    public int PlayerId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int Gold { get; set; }
    public string Role { get; set; } = string.Empty;
    public bool IsLocked { get; set; }
    public string? GuildName { get; set; }
}

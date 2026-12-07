namespace GuildManagement.Models;

public class Player
{
    public int PlayerId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public int Gold { get; set; }
    public PlayerRole Role { get; set; } = PlayerRole.Player;
    public bool IsLocked { get; set; }

    public GuildMember? GuildMember { get; set; }
    public ICollection<JoinRequest> JoinRequests { get; set; } = new List<JoinRequest>();
}

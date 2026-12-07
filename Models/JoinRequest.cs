namespace GuildManagement.Models;

public class JoinRequest
{
    public int RequestId { get; set; }
    public int PlayerId { get; set; }
    public int? GuildId { get; set; }
    public JoinRequestStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? HandledAt { get; set; }

    public Player Player { get; set; } = null!;
    public Guild? Guild { get; set; }
}

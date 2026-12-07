using System.ComponentModel.DataAnnotations;

namespace GuildManagement.DTOs.GuildMember;

public class GuildMemberDto
{
    public int PlayerId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Rank { get; set; } = string.Empty;
    public int ContributedGold { get; set; }
    public DateTime JoinedAt { get; set; }
}

public class DonateRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Số vàng góp phải lớn hơn 0")]
    public int Amount { get; set; }
}

public class UpdateRankRequest
{
    [Required(ErrorMessage = "Cấp bậc không được để trống")]
    [RegularExpression("^(Officer|Member)$", ErrorMessage = "Cấp bậc chỉ có thể là Officer hoặc Member")]
    public string Rank { get; set; } = string.Empty;
}

public class TransferLeaderRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "PlayerId không hợp lệ")]
    public int PlayerId { get; set; }
}

public class DonateResultDto
{
    public int Gold { get; set; }
    public int Treasury { get; set; }
    public int ContributedGold { get; set; }
}

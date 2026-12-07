using System.ComponentModel.DataAnnotations;

namespace GuildManagement.DTOs.Guild;

public class GuildListItemDto
{
    public int GuildId { get; set; }
    public string GuildName { get; set; } = string.Empty;
    public string LeaderName { get; set; } = string.Empty;
    public int MemberCount { get; set; }
    public int MaxMembers { get; set; }
    public int Treasury { get; set; }
}

public class CreateGuildRequest
{
    [Required(ErrorMessage = "Tên bang hội không được để trống")]
    [StringLength(50, ErrorMessage = "Tên bang hội tối đa 50 ký tự")]
    public string GuildName { get; set; } = string.Empty;
}

public class UpdateGuildRequest
{
    [StringLength(50, ErrorMessage = "Tên bang hội tối đa 50 ký tự")]
    public string? GuildName { get; set; }

    [Range(10, 50, ErrorMessage = "Số thành viên tối đa phải từ 10 đến 50")]
    public int? MaxMembers { get; set; }
}

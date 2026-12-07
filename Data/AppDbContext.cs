using GuildManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace GuildManagement.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Player> Players => Set<Player>();
    public DbSet<Guild> Guilds => Set<Guild>();
    public DbSet<GuildMember> GuildMembers => Set<GuildMember>();
    public DbSet<JoinRequest> JoinRequests => Set<JoinRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Player>(entity =>
        {
            entity.ToTable("Player", table =>
            {
                table.HasCheckConstraint("CK_Player_Gold", "`Gold` >= 0");
                table.HasCheckConstraint("CK_Player_Role", "`Role` IN ('Player','Admin')");
            });

            entity.HasKey(x => x.PlayerId);

            entity.Property(x => x.Username)
                .HasColumnType("varchar(20)")
                .UseCollation("utf8mb4_0900_as_ci")
                .IsRequired();

            entity.HasIndex(x => x.Username).IsUnique();

            entity.Property(x => x.DisplayName)
                .HasColumnType("varchar(50)")
                .UseCollation("utf8mb4_0900_ai_ci")
                .IsRequired();

            entity.Property(x => x.PasswordHash)
                .HasColumnType("varchar(255)")
                .IsRequired();

            entity.Property(x => x.Gold).IsRequired();

            entity.Property(x => x.Role)
                .HasConversion<string>()
                .HasColumnType("varchar(10)")
                .IsRequired();

            entity.Property(x => x.IsLocked)
                .HasColumnType("bit(1)")
                .IsRequired();
        });

        modelBuilder.Entity<Guild>(entity =>
        {
            entity.ToTable("Guild", table =>
            {
                table.HasCheckConstraint("CK_Guild_MaxMembers", "`MaxMembers` BETWEEN 10 AND 50");
                table.HasCheckConstraint("CK_Guild_Treasury", "`Treasury` >= 0");
            });

            entity.HasKey(x => x.GuildId);

            entity.Property(x => x.GuildName)
                .HasColumnType("varchar(50)")
                .UseCollation("utf8mb4_0900_as_ci")
                .IsRequired();

            entity.HasIndex(x => x.GuildName).IsUnique();

            entity.Property(x => x.MaxMembers).IsRequired();
            entity.Property(x => x.Treasury).IsRequired();
            entity.Property(x => x.CreatedAt).IsRequired();
        });

        modelBuilder.Entity<GuildMember>(entity =>
        {
            entity.ToTable("GuildMember", table =>
            {
                table.HasCheckConstraint("CK_GuildMember_Rank", "`Rank` IN ('Leader','Officer','Member')");
                table.HasCheckConstraint("CK_GuildMember_ContributedGold", "`ContributedGold` >= 0");
            });

            entity.HasKey(x => x.PlayerId);

            entity.Property(x => x.Rank)
                .HasConversion<string>()
                .HasColumnType("varchar(10)")
                .IsRequired();

            entity.Property(x => x.ContributedGold).IsRequired();
            entity.Property(x => x.JoinedAt).IsRequired();

            entity.HasIndex(x => x.GuildId);

            entity.HasOne(x => x.Player)
                .WithOne(x => x.GuildMember)
                .HasForeignKey<GuildMember>(x => x.PlayerId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Guild)
                .WithMany(x => x.Members)
                .HasForeignKey(x => x.GuildId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<JoinRequest>(entity =>
        {
            entity.ToTable("JoinRequest", table =>
            {
                table.HasCheckConstraint("CK_JoinRequest_Status", "`Status` IN ('Pending','Accepted','Rejected','Cancelled')");
            });

            entity.HasKey(x => x.RequestId);

            entity.Property(x => x.Status)
                .HasConversion<string>()
                .HasColumnType("varchar(10)")
                .IsRequired();

            entity.Property(x => x.CreatedAt).IsRequired();
            entity.Property(x => x.HandledAt);

            entity.HasIndex(x => new { x.GuildId, x.Status });
            entity.HasIndex(x => new { x.PlayerId, x.Status });

            entity.HasOne(x => x.Player)
                .WithMany(x => x.JoinRequests)
                .HasForeignKey(x => x.PlayerId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Guild)
                .WithMany(x => x.JoinRequests)
                .HasForeignKey(x => x.GuildId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}

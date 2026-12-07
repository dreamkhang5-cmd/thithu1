using GuildManagement.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GuildManagement.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=localhost;Port=3306;Database=GuildDb;User=root;Password=;CharSet=utf8mb4;";

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseMySql(connectionString, ServerVersion.Parse("8.0.16-mysql"));
        return new AppDbContext(optionsBuilder.Options);
    }

    public AppDbContext ApplyDesignTimeDbContext(DbContextOptions<AppDbContext> options)
    {
        return new AppDbContext(options);
    }
}

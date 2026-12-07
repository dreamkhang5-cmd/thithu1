using System.Text.Json;
using GuildManagement.Authorization;
using GuildManagement.Data;
using GuildManagement.Exceptions;
using GuildManagement.Middleware;
using GuildManagement.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false);

builder.Services.AddControllers();

builder.Services.AddSingleton<IConfigureOptions<ApiBehaviorOptions>, ConfigureApiBehavior>();

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        ServerVersion.Parse("8.0.16-mysql"));
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.Zero,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? string.Empty))
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (context.Request.Cookies.TryGetValue("auth_token", out var token))
                {
                    context.Token = token;
                }

                return Task.CompletedTask;
            },
            OnChallenge = context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json; charset=utf-8";
                return context.Response.WriteAsJsonAsync(new { message = "Bạn cần đăng nhập để tiếp tục" });
            },
            OnForbidden = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json; charset=utf-8";
                return context.Response.WriteAsJsonAsync(new { message = "Bạn không có quyền thực hiện chức năng này" });
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("PlayerOnly", policy => policy.RequireRole("Player", "Admin"));
    options.AddPolicy("GuildMember", policy => policy.AddRequirements(new RankRequirement(GuildManagement.Models.GuildRank.Member)));
    options.AddPolicy("OfficerOrLeader", policy => policy.AddRequirements(new RankRequirement(GuildManagement.Models.GuildRank.Officer)));
    options.AddPolicy("LeaderOnly", policy => policy.AddRequirements(new RankRequirement(GuildManagement.Models.GuildRank.Leader)));
});

builder.Services.AddSingleton<IAuthorizationHandler, RankAuthorizationHandler>();
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, JsonAuthorizationMiddlewareResultHandler>();
builder.Services.AddSingleton<TokenRevocationService>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<Microsoft.AspNetCore.Identity.IPasswordHasher<GuildManagement.Models.Player>, Microsoft.AspNetCore.Identity.PasswordHasher<GuildManagement.Models.Player>>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<PlayerService>();
builder.Services.AddScoped<GuildService>();
builder.Services.AddScoped<GuildMemberService>();
builder.Services.AddScoped<JoinRequestService>();
builder.Services.AddScoped<AdminService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Guild Management API",
        Version = "v1",
        Description = "API quản lý bang hội theo đề GAM106 – Đề thi thử 2. Đăng nhập qua POST /api/auth/login để nhận cookie HttpOnly auth_token; Swagger UI sẽ gửi cookie tự động (không cần nút Authorize)."
    });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

var app = builder.Build();

var logger = app.Services.GetRequiredService<ILogger<Program>>();
await RunMigrationsAndSeed(app);

if (app.Environment.IsDevelopment() || builder.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseStatusCodePages(async context =>
{
    if (context.HttpContext.Response.StatusCode is not (StatusCodes.Status404NotFound or StatusCodes.Status405MethodNotAllowed))
    {
        return;
    }

    context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
    var message = context.HttpContext.Response.StatusCode == StatusCodes.Status404NotFound
        ? "Không tìm thấy tài nguyên"
        : "Phương thức không được phép";
    await context.HttpContext.Response.WriteAsJsonAsync(new { message });
});
app.UseRouting();
app.UseAuthentication();
app.UseMiddleware<AccountValidationMiddleware>();
app.UseAuthorization();
app.MapControllers();

app.Run();

static async Task RunMigrationsAndSeed(WebApplication app)
{
    try
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        var hasher = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.IPasswordHasher<GuildManagement.Models.Player>>();
        await SeedData.InitializeAsync(db, hasher);
    }
    catch (Exception ex)
    {
        ILogger loggerRef = app.Services.GetRequiredService<ILogger<Program>>();
        loggerRef.LogError(ex, "Không thể khởi tạo database GuildDb: vui lòng kiểm tra MySQL và cấu hình ConnectionStrings__DefaultConnection");
        throw;
    }
}

public class ConfigureApiBehavior : IConfigureOptions<ApiBehaviorOptions>
{
    public void Configure(ApiBehaviorOptions options)
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var message = context.ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .FirstOrDefault(error => !string.IsNullOrWhiteSpace(error));

            return new BadRequestObjectResult(new { message = string.IsNullOrWhiteSpace(message) ? "Dữ liệu không hợp lệ" : message });
        };
    }
}

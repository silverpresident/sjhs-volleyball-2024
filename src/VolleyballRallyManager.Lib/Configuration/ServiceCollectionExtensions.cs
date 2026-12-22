using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VolleyballRallyManager.Lib.Data;
using VolleyballRallyManager.Lib.McpTools;
using VolleyballRallyManager.Lib.Services;
using VolleyballRallyManager.Lib.Workers;

namespace VolleyballRallyManager.Lib.Configuration;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddVolleyballRallyServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Configuration
        services.Configure<DatabaseSettings>(
            configuration.GetSection(DatabaseSettings.SectionName));

        // Database
        var dbSettings = configuration
            .GetSection(DatabaseSettings.SectionName)
            .Get<DatabaseSettings>();

        if (dbSettings == null)
        {
            dbSettings = new DatabaseSettings();
        }
            
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("Database settings are not configured");
        }

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                b => b.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

        // HttpContextAccessor for user identification in services & tools
        services.AddHttpContextAccessor();

        // Services
        services.AddScoped<IMatchService, MatchService>();
        services.AddScoped<IBulletinService, BulletinService>();
        services.AddScoped<IAnnouncementService, AnnouncementService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IDivisionService, DivisionService>();
        services.AddScoped<ITeamGenerationService, TeamGenerationService>();
        services.AddScoped<ITournamentService, TournamentService>();
        services.AddScoped<IActiveTournamentService, ActiveTournamentService>();
        services.AddScoped<IRoundService, RoundService>();
        services.AddScoped<IRanksService, RanksService>();
        services.AddScoped<ITournamentRoundService, TournamentRoundService>();
        services.AddScoped<ITournamentAwardService, TournamentAwardService>();
        services.AddScoped<IChatService, ChatService>();
        services.AddScoped<IOAuthFlowService, OAuthFlowService>();
        services.AddScoped<ISignalRNotificationService, SignalRNotificationService>();
        services.AddSingleton<GroupService>();

        // MCP Server & Tools Setup
        services.AddMcpServer()
            .WithHttpTransport()
            .WithResources<McpDocumentationResources>()
            .WithTools<TeamsMcpTools>()
            .WithTools<MatchesMcpTools>()
            .WithTools<TournamentRoundsMcpTools>()
            .WithTools<AnnouncementsMcpTools>()
            .WithTools<BulletinsMcpTools>()
            .WithTools<ChatMcpTools>()
            .WithTools<TournamentsMcpTools>()
            .WithTools<UserManagementMcpTools>()
            .WithTools<DivisionsMcpTools>()
            .WithTools<RoundTemplatesMcpTools>()
            .WithTools<ActiveTournamentMcpTools>()
            .WithTools<TournamentAwardsMcpTools>();

        // Scoring Channel and Workers
        services.AddSingleton<ScoringChannel>();
        services.AddSingleton<TournamentChannel>();
        services.AddHostedService<ScoringAutomationWorker>();
        services.AddHostedService<TournamentAutomationWorker>();
        
        // SignalR
        services.AddSignalR();

        return services;
    }
}

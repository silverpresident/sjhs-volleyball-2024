using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>
/// MCP Tools for Managing Teams.
/// </summary>
public class TeamsMcpTools : McpToolBase
{
    private readonly ITeamService _teamService;
    private readonly ITeamGenerationService? _teamGenerationService;
    private readonly ILogger<TeamsMcpTools> _logger;

    public TeamsMcpTools(
        ITeamService teamService,
        ITeamGenerationService? teamGenerationService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<TeamsMcpTools> logger) : base(httpContextAccessor)
    {
        _teamService = teamService;
        _teamGenerationService = teamGenerationService;
        _logger = logger;
    }

    /// <summary>Compatibility constructor for callers that only need team CRUD tools.</summary>
    public TeamsMcpTools(ITeamService teamService, IHttpContextAccessor httpContextAccessor, ILogger<TeamsMcpTools> logger)
        : this(teamService, null, httpContextAccessor, logger) { }


    [McpServerTool]
    [Description("Retrieves all teams registered in the tournament system.")]
    public async Task<string> GetTeamsAsync()
    {
        RequireAuthenticated();
        _logger.LogInformation("MCP Tool get_teams invoked by user {User}", CurrentUserName);
        var teams = await _teamService.GetTeamsAsync();
        var resultList = teams.Select(t => new
        {
            t.Id,
            t.Name,
            t.School,
            t.Color,
            t.LogoUrl
        });
        return McpJson.Success(resultList);
    }

    [McpServerTool]
    [Description("Retrieves details of a specific team by ID.")]
    public async Task<string> GetTeamByIdAsync(
        [Description("The unique GUID of the team.")] string teamId)
    {
        _logger.LogInformation("MCP Tool get_team_by_id invoked for {TeamId} by user {User}", teamId, CurrentUserName);
        if (!Guid.TryParse(teamId, out var id))
        {
            return McpJson.Error("Invalid team GUID format.");
        }

        var team = await _teamService.GetTeamAsync(id);
        if (team == null)
        {
            return McpJson.Error("Team not found.");
        }

        return McpJson.Success(new
        {
            team.Id,
            team.Name,
            team.School,
            team.Color,
            team.LogoUrl
        });
    }

    [McpServerTool]
    [Description("Creates a new team on behalf of the authenticated user.")]
    public async Task<string> CreateTeamAsync(
        [Description("Name of the team.")] string name,
        [Description("School or organization name.")] string school,
        [Description("Team color.")] string color = "Green/Gold",
        [Description("Optional Logo URL.")] string? logoUrl = null)
    {
        RequireRole("Administrator");
        var currentUser = CurrentUserId;
        _logger.LogInformation("MCP Tool create_team invoked by user {User} for team {Name}", currentUser, name);

        var team = new Team
        {
            Id = Guid.NewGuid(),
            Name = name,
            School = school,
            Color = color,
            LogoUrl = logoUrl,
            CreatedAt = DateTime.Now,
            CreatedBy = currentUser
        };

        var created = await _teamService.CreateTeamAsync(team);
        return McpJson.Success(new
        {
            success = created != null,
            teamId = created?.Id,
            message = created != null ? "Team created successfully." : "Failed to create team."
        });
    }

    [McpServerTool]
    [Description("Updates existing team details on behalf of the authenticated user.")]
    public async Task<string> UpdateTeamAsync(
        [Description("The unique GUID of the team.")] string teamId,
        [Description("New name for the team.")] string name,
        [Description("New school name.")] string school,
        [Description("New team color.")] string color)
    {
        RequireRole("Administrator");
        var currentUser = CurrentUserId;
        _logger.LogInformation("MCP Tool update_team invoked by user {User} for team {TeamId}", currentUser, teamId);

        if (!Guid.TryParse(teamId, out var id))
        {
            return McpJson.Error("Invalid team GUID format.");
        }

        var team = await _teamService.GetTeamAsync(id);
        if (team == null)
        {
            return McpJson.Error("Team not found.");
        }

        team.Name = name;
        team.School = school;
        team.Color = color;
        team.UpdatedBy = currentUser;
        team.UpdatedAt = DateTime.Now;

        var updated = await _teamService.UpdateTeamAsync(team);
        return McpJson.Success(new
        {
            success = updated != null,
            teamId = updated?.Id,
            message = updated != null ? "Team updated successfully." : "Failed to update team."
        });
    }

    [McpServerTool]
    [Description("Deletes a team by ID on behalf of the authenticated user.")]
    public async Task<string> DeleteTeamAsync(
        [Description("The unique GUID of the team to delete.")] string teamId)
    {
        RequireRole("Administrator");
        _logger.LogInformation("MCP Tool delete_team invoked for {TeamId} by user {User}", teamId, CurrentUserName);
        if (!Guid.TryParse(teamId, out var id))
        {
            return McpJson.Error("Invalid team GUID format.");
        }

        var result = await _teamService.DeleteTeamAsync(id);
        return McpJson.Success(new
        {
            success = result,
            message = result ? "Team deleted successfully." : "Failed to delete team."
        });
    }

    [McpServerTool]
    [Description("Generates fictional teams for development or demonstration. Administrator access is required.")]
    public async Task<string> GenerateSampleTeamsAsync(int count)
    {
        RequireRole("Administrator");
        if (count is < 1 or > 100) return McpJson.Error("count must be between 1 and 100.");
        if (_teamGenerationService == null) return McpJson.Error("Sample team generation is unavailable.");
        var teams = await _teamGenerationService.GenerateRandomTeamsAsync(count);
        return McpJson.Success(teams.Select(t => new { t.Id, t.Name, t.School }));
    }
}

using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>MCP operations for tournaments, divisions, and tournament team assignments.</summary>
public sealed class TournamentsMcpTools : McpToolBase
{
    private readonly ITournamentService _service;
    private readonly ILogger<TournamentsMcpTools> _logger;

    public TournamentsMcpTools(ITournamentService service, IHttpContextAccessor accessor, ILogger<TournamentsMcpTools> logger) : base(accessor)
    {
        _service = service;
        _logger = logger;
    }

    [McpServerTool, Description("Lists tournaments.")]
    public async Task<string> GetTournamentsAsync()
    {
        RequireAuthenticated();
        var items = await _service.GetAllTournamentsAsync();
        return McpJson.Success(items.Select(t => new { t.Id, t.Name, t.Description, t.TournamentDate, t.IsActive, t.RegistrationUrl }));
    }

    [McpServerTool, Description("Gets the active tournament.")]
    public async Task<string> GetActiveTournamentAsync()
    {
        RequireAuthenticated();
        var t = await _service.GetActiveTournamentAsync();
        return t == null ? McpJson.Error("No active tournament.") : McpJson.Success(new { t.Id, t.Name, t.Description, t.TournamentDate, t.IsActive, t.RegistrationUrl });
    }

    [McpServerTool, Description("Creates a tournament.")]
    public async Task<string> CreateTournamentAsync(string name, string description, DateTime tournamentDate, string? registrationUrl = null)
    {
        RequireRole("Administrator");
        if (string.IsNullOrWhiteSpace(name)) return McpJson.Error("name is required.");
        var t = new Tournament { Name = name.Trim(), Description = description ?? string.Empty, TournamentDate = tournamentDate, RegistrationUrl = registrationUrl, CreatedBy = CurrentUserId };
        await _service.CreateTournamentAsync(t);
        _logger.LogInformation("MCP created tournament {TournamentId} for user {UserId}", t.Id, CurrentUserId);
        return McpJson.Success(new { t.Id, t.Name });
    }

    [McpServerTool, Description("Sets a tournament as active.")]
    public async Task<string> SetActiveTournamentAsync(string tournamentId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(tournamentId, out var id)) return McpJson.Error("tournamentId must be a GUID.");
        var t = await _service.GetTournamentByIdAsync(id);
        if (t == null) return McpJson.Error("Tournament not found.");
        await _service.SetActiveTournamentAsync(id);
        return McpJson.Success(new { tournamentId = id, isActive = true });
    }

    [McpServerTool, Description("Updates tournament details.")]
    public async Task<string> UpdateTournamentAsync(string tournamentId, string name, string description, DateTime tournamentDate, string? registrationUrl = null)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(tournamentId, out var id)) return McpJson.Error("tournamentId must be a GUID.");
        var t = await _service.GetTournamentByIdAsync(id);
        if (t == null) return McpJson.Error("Tournament not found.");
        t.Name = name.Trim(); t.Description = description ?? string.Empty; t.TournamentDate = tournamentDate; t.RegistrationUrl = registrationUrl; t.UpdatedBy = CurrentUserId; t.UpdatedAt = DateTime.Now;
        await _service.UpdateTournamentAsync(t);
        return McpJson.Success(new { t.Id, t.Name, t.TournamentDate });
    }

    [McpServerTool, Description("Gets divisions registered in a tournament.")]
    public async Task<string> GetTournamentDivisionsAsync(string tournamentId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(tournamentId, out var id)) return McpJson.Error("tournamentId must be a GUID.");
        var items = await _service.GetTournamentDivisionsAsync(id);
        return McpJson.Success(items.Select(d => new { d.Id, d.Name, d.ColorHex }));
    }

    [McpServerTool, Description("Adds a division to a tournament.")]
    public async Task<string> AddDivisionToTournamentAsync(string tournamentId, string divisionId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(tournamentId, out var tid) || !Guid.TryParse(divisionId, out var did)) return McpJson.Error("Both IDs must be GUIDs.");
        await _service.AddDivisionToTournamentAsync(tid, did);
        return McpJson.Success(new { tournamentId = tid, divisionId = did });
    }

    [McpServerTool, Description("Removes a division from a tournament.")]
    public async Task<string> RemoveDivisionFromTournamentAsync(string tournamentId, string divisionId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(tournamentId, out var tid) || !Guid.TryParse(divisionId, out var did)) return McpJson.Error("Both IDs must be GUIDs.");
        await _service.RemoveDivisionFromTournamentAsync(tid, did);
        return McpJson.Success(new { tournamentId = tid, divisionId = did });
    }

    [McpServerTool, Description("Lists teams registered in a tournament.")]
    public async Task<string> GetTournamentTeamsAsync(string tournamentId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(tournamentId, out var id)) return McpJson.Error("tournamentId must be a GUID.");
        var items = await _service.GetTournamentTeamsAsync(id);
        return McpJson.Success(items.Select(t => new { t.Id, t.Name, t.School }));
    }

    [McpServerTool, Description("Adds a team to a tournament division.")]
    public async Task<string> AddTeamToTournamentAsync(string tournamentId, string teamId, string divisionId, string group = "", int seedNumber = 0)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(tournamentId, out var tid) || !Guid.TryParse(teamId, out var team) || !Guid.TryParse(divisionId, out var division)) return McpJson.Error("All IDs must be GUIDs.");
        if (seedNumber < 0) return McpJson.Error("seedNumber cannot be negative.");
        await _service.AddTeamToTournamentAsync(tid, team, division, group ?? string.Empty, seedNumber);
        return McpJson.Success(new { tournamentId = tid, teamId = team, divisionId = division });
    }

    [McpServerTool, Description("Removes a team from a tournament.")]
    public async Task<string> RemoveTeamFromTournamentAsync(string tournamentId, string teamId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(tournamentId, out var tid) || !Guid.TryParse(teamId, out var team)) return McpJson.Error("Both IDs must be GUIDs.");
        await _service.RemoveTeamFromTournamentAsync(tid, team);
        return McpJson.Success(new { tournamentId = tid, teamId = team });
    }
}

using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using VolleyballRallyManager.Lib.Common;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>MCP tools for active tournament operations and summary data.</summary>
public sealed class ActiveTournamentMcpTools : McpToolBase
{
    private readonly IActiveTournamentService _service;
    private readonly IMatchService _matchService;
    private readonly ILogger<ActiveTournamentMcpTools> _logger;

    public ActiveTournamentMcpTools(IActiveTournamentService service, IMatchService matchService, IHttpContextAccessor accessor, ILogger<ActiveTournamentMcpTools> logger) : base(accessor)
    { _service = service; _matchService = matchService; _logger = logger; }

    [McpServerTool, Description("Gets divisions and team counts for the active tournament.")]
    public async Task<string> GetActiveTournamentSummaryAsync()
    {
        RequireAuthenticated();
        var tournament = await _service.GetActiveTournamentAsync();
        if (tournament == null) return McpJson.Error("No active tournament.");
        var divisions = await _service.GetTournamentDivisionsAsync();
        var results = new List<object>();
        foreach (var item in divisions)
            results.Add(new { item.DivisionId, item.Division.Name, teamCount = await _service.GetTournamentTeamsCountAsync(item.DivisionId) });
        return McpJson.Success(new { tournament.Id, tournament.Name, tournament.TournamentDate, divisions = results, totalTeams = await _service.TeamCountAsync(), totalMatches = await _service.MatchCountAsync() });
    }

    [McpServerTool, Description("Gets active tournament matches filtered by optional division, round, group, and team.")]
    public async Task<string> GetActiveTournamentMatchesAsync(string? divisionId = null, string? roundId = null, string? groupName = null, string? teamId = null)
    {
        RequireAuthenticated();
        if (!TryOptionalGuid(divisionId, out var division) || !TryOptionalGuid(roundId, out var round) || !TryOptionalGuid(teamId, out var team)) return McpJson.Error("Optional IDs must be GUIDs when supplied.");
        var matches = await _service.GetMatchesAsync(division, round, groupName, team);
        return McpJson.Success(matches.Select(m => new { m.Id, m.TournamentId, m.DivisionId, m.GroupName, m.TournamentRoundId, m.MatchNumber, m.HomeTeamId, m.AwayTeamId, m.HomeTeamScore, m.AwayTeamScore, m.IsFinished, m.ScheduledTime, m.CourtLocation }));
    }

    [McpServerTool, Description("Gets active tournament team counts, optionally by division.")]
    public async Task<string> GetActiveTournamentTeamCountAsync(string? divisionId = null)
    {
        RequireAuthenticated();
        if (!TryOptionalGuid(divisionId, out var division)) return McpJson.Error("divisionId must be a GUID when supplied.");
        return McpJson.Success(new { divisionId = division, count = await _service.TeamCountAsync(division) });
    }

    [McpServerTool, Description("Gets active tournament match counts, optionally by state and division.")]
    public async Task<string> GetActiveTournamentMatchCountAsync(string matchState = "None", string? divisionId = null)
    {
        RequireAuthenticated();
        if (!Enum.TryParse<MatchState>(matchState, true, out var state) || !TryOptionalGuid(divisionId, out var division)) return McpJson.Error("matchState or divisionId is invalid.");
        return McpJson.Success(new { matchState = state, divisionId = division, count = await _service.MatchCountAsync(state, division) });
    }

    [McpServerTool, Description("Gets the earliest upcoming unfinished match time in the active tournament, or a future suggested time when none remains.")]
    public async Task<string> GetNextMatchStartTimeAsync()
    {
        RequireAuthenticated();
        return McpJson.Success(new { startTime = await _service.GetNextMatchStartTimeAsync() });
    }

    [McpServerTool, Description("Gets the active tournament schedule for one court in the system's local timezone, including the next match.")]
    public async Task<string> GetCourtScheduleAsync(string courtLocation, DateTime? fromTime = null, DateTime? toTime = null)
    {
        RequireAuthenticated();
        if (string.IsNullOrWhiteSpace(courtLocation)) return McpJson.Error("courtLocation is required.");
        var tournament = await _service.GetActiveTournamentAsync();
        if (tournament == null) return McpJson.Error("No active tournament.");
        var from = ToSystemLocal(fromTime ?? DateTime.Now);
        var to = toTime.HasValue ? ToSystemLocal(toTime.Value) : (DateTime?)null;
        if (to.HasValue && to.Value < from) return McpJson.Error("toTime must be at or after fromTime.");
        var matches = (await _matchService.GetTournamentScheduleAsync(tournament.Id))
            .Where(m => string.Equals(m.CourtLocation, courtLocation.Trim(), StringComparison.OrdinalIgnoreCase)
                && ToSystemLocal(m.ScheduledTime) >= from
                && (!to.HasValue || ToSystemLocal(m.ScheduledTime) <= to.Value))
            .OrderBy(m => m.ScheduledTime)
            .ToList();
        var next = matches.FirstOrDefault(m => ToSystemLocal(m.ScheduledTime) >= DateTime.Now);
        return McpJson.Success(new
        {
            tournamentId = tournament.Id,
            courtLocation = courtLocation.Trim(),
            fromTime = from,
            toTime = to,
            nextMatch = next == null ? null : new { next.Id, next.MatchNumber, next.ScheduledTime, next.HomeTeamId, next.AwayTeamId },
            matches = matches.Select(m => new { m.Id, m.MatchNumber, m.ScheduledTime, m.HomeTeamId, m.AwayTeamId, m.HomeTeamScore, m.AwayTeamScore, m.IsFinished, m.DivisionId, m.GroupName })
        });
    }

    [McpServerTool, Description("Adds an existing team to an active tournament division.")]
    public async Task<string> AddTeamToActiveTournamentAsync(string teamId, string divisionId, string groupName = "", int seedNumber = 0, int rating = 0)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(teamId, out var team) || !Guid.TryParse(divisionId, out var division)) return McpJson.Error("Both IDs must be GUIDs.");
        if (seedNumber < 0 || rating < 0) return McpJson.Error("seedNumber and rating cannot be negative.");
        var result = await _service.AddTeamAsync(team, division, groupName ?? string.Empty, seedNumber, rating);
        return McpJson.Success(new { result.Id, result.TeamId, result.DivisionId, result.GroupName, result.SeedNumber, result.Rating });
    }

    [McpServerTool, Description("Updates a team's active tournament division assignment and seed/group/rating values.")]
    public async Task<string> SetActiveTournamentTeamAsync(string teamId, string divisionId, string groupName = "", int seedNumber = 0, int rating = 0)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(teamId, out var team) || !Guid.TryParse(divisionId, out var division)) return McpJson.Error("Both IDs must be GUIDs.");
        if (seedNumber < 0 || rating < 0) return McpJson.Error("seedNumber and rating cannot be negative.");
        var result = await _service.SetTeamAsync(team, division, groupName ?? string.Empty, seedNumber, rating);
        return McpJson.Success(new { result.Id, result.TeamId, result.DivisionId, result.GroupName, result.SeedNumber, result.Rating });
    }

    [McpServerTool, Description("Removes a team from the active tournament.")]
    public async Task<string> RemoveTeamFromActiveTournamentAsync(string teamId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(teamId, out var id)) return McpJson.Error("teamId must be a GUID.");
        await _service.RemoveTeamAsync(id);
        _logger.LogInformation("MCP user {UserId} removed team {TeamId} from the active tournament", CurrentUserId, id);
        return McpJson.Success(new { teamId = id, removed = true });
    }

    [McpServerTool, Description("Updates the divisions associated with the active tournament.")]
    public async Task<string> SetActiveTournamentDivisionsAsync(List<string> divisionIds)
    {
        RequireRole("Administrator");
        var ids = new List<Guid>();
        foreach (var value in divisionIds)
            if (!Guid.TryParse(value, out var id)) return McpJson.Error("Every division ID must be a GUID."); else ids.Add(id);
        try
        {
            await _service.UpdateTournamentDivisionsAsync(ids);
            return McpJson.Success(new { divisionIds = ids.Distinct() });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "MCP set_active_tournament_divisions validation failed for user {UserId}", CurrentUserId);
            return McpJson.Error(ex.Message);
        }
    }

    [McpServerTool, Description("Lists divisions available to add to the active tournament.")]
    public async Task<string> GetAvailableDivisionsAsync()
    {
        RequireAuthenticated();
        var items = await _service.GetAvailableDivisionsAsync();
        return McpJson.Success(items.Select(d => new { d.Id, d.Name, d.ColorHex }));
    }

    [McpServerTool, Description("Lists teams available to add to the active tournament.")]
    public async Task<string> GetAvailableTeamsAsync()
    {
        RequireRole("Administrator");
        var items = await _service.GetAvailableTeamsAsync();
        return McpJson.Success(items.Select(t => new { t.Id, t.Name, t.School, t.Color, t.LogoUrl }));
    }

    [McpServerTool, Description("Gets the most recent active tournament matches.")]
    public async Task<string> GetRecentActiveTournamentMatchesAsync(int count = 10)
    {
        RequireAuthenticated();
        count = Math.Clamp(count, 1, 50);
        var items = await _service.RecentMatchesAsync(count);
        return McpJson.Success(items.Select(m => new { m.Id, m.MatchNumber, m.HomeTeamId, m.AwayTeamId, m.HomeTeamScore, m.AwayTeamScore, m.IsFinished, m.ScheduledTime, m.CourtLocation }));
    }

    private static bool TryOptionalGuid(string? value, out Guid? id)
    {
        id = null;
        if (string.IsNullOrWhiteSpace(value)) return true;
        if (!Guid.TryParse(value, out var parsed)) return false;
        id = parsed;
        return true;
    }

    private static DateTime ToSystemLocal(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value.ToLocalTime(),
        DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Local),
        _ => value
    };
}

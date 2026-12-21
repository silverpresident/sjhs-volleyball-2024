using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>
/// MCP Tools for Managing Matches and Scores.
/// </summary>
public class MatchesMcpTools : McpToolBase
{
    private readonly IMatchService _matchService;
    private readonly ILogger<MatchesMcpTools> _logger;

    public MatchesMcpTools(
        IMatchService matchService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<MatchesMcpTools> logger) : base(httpContextAccessor)
    {
        _matchService = matchService;
        _logger = logger;
    }


    [McpServerTool]
    [Description("Retrieves all matches in the tournament system.")]
    public async Task<string> GetMatchesAsync()
    {
        RequireAuthenticated();
        _logger.LogInformation("MCP Tool get_matches invoked by user {User}", CurrentUserName);

        var matches = await _matchService.GetMatchesAsync();
        var resultList = matches.Select(m => new
        {
            m.Id,
            m.MatchNumber,
            m.HomeTeamId,
            m.AwayTeamId,
            m.HomeTeamScore,
            m.AwayTeamScore,
            m.IsFinished,
            m.CourtLocation,
            m.GroupName,
            m.ScheduledTime
        });

        return McpJson.Success(resultList);
    }

    [McpServerTool]
    [Description("Retrieves detailed information for a specific match by ID.")]
    public async Task<string> GetMatchDetailsAsync(
        [Description("The unique GUID of the match.")] string matchId)
    {
        _logger.LogInformation("MCP Tool get_match_details invoked for {MatchId} by user {User}", matchId, CurrentUserName);

        if (!Guid.TryParse(matchId, out var id))
        {
            return McpJson.Error("Invalid match GUID format.");
        }

        var match = await _matchService.GetMatchAsync(id);
        if (match == null)
        {
            return McpJson.Error("Match not found.");
        }

        return McpJson.Success(new
        {
            match.Id,
            match.MatchNumber,
            match.HomeTeamId,
            match.AwayTeamId,
            match.HomeTeamScore,
            match.AwayTeamScore,
            match.IsFinished,
            match.CourtLocation,
            match.GroupName,
            match.ScheduledTime,
            match.ActualStartTime
        });
    }

    [McpServerTool]
    [Description("Updates the score of a match on behalf of the authenticated user.")]
    public async Task<string> UpdateMatchScoreAsync(
        [Description("The unique GUID of the match.")] string matchId,
        [Description("Score for the Home Team.")] int homeScore,
        [Description("Score for the Away Team.")] int awayScore)
    {
        RequireRole("Administrator", "Judge", "Referee", "Scorekeeper");
        var currentUser = CurrentUserId;
        _logger.LogInformation("MCP Tool update_match_score invoked by user {User} for match {MatchId}", currentUser, matchId);

        if (!Guid.TryParse(matchId, out var id))
        {
            return McpJson.Error("Invalid match GUID format.");
        }

        var match = await _matchService.UpdateMatchScoreAsync(id, homeScore, awayScore, currentUser);
        return McpJson.Success(new
        {
            success = match != null,
            message = match != null ? "Match score updated successfully." : "Failed to update match score."
        });
    }

    [McpServerTool]
    [Description("Assigns a court location to a match on behalf of the authenticated user.")]
    public async Task<string> AssignCourtAsync(
        [Description("The unique GUID of the match.")] string matchId,
        [Description("Court location name or number.")] string courtLocation)
    {
        RequireRole("Administrator", "Judge");
        var currentUser = CurrentUserId;
        _logger.LogInformation("MCP Tool assign_court invoked by user {User} for match {MatchId}", currentUser, matchId);

        if (!Guid.TryParse(matchId, out var id))
        {
            return McpJson.Error("Invalid match GUID format.");
        }

        var match = await _matchService.UpdateLocationAsync(id, courtLocation, currentUser);
        return McpJson.Success(new
        {
            success = match != null,
            message = match != null ? "Court location updated successfully." : "Failed to update court location."
        });
    }

    [McpServerTool]
    [Description("Raises a dispute on a match on behalf of the authenticated user.")]
    public async Task<string> DisputeMatchAsync(
        [Description("The unique GUID of the match.")] string matchId)
    {
        RequireRole("Administrator", "Judge", "Referee", "Scorekeeper");
        var currentUser = CurrentUserId;
        _logger.LogInformation("MCP Tool dispute_match invoked by user {User} for match {MatchId}", currentUser, matchId);

        if (!Guid.TryParse(matchId, out var id))
        {
            return McpJson.Error("Invalid match GUID format.");
        }

        var match = await _matchService.RaiseDisputeAsync(id, currentUser);
        return McpJson.Success(new
        {
            success = match != null,
            message = match != null ? "Match dispute registered." : "Failed to register dispute."
        });
    }

    [McpServerTool]
    [Description("Starts a match.")]
    public async Task<string> StartMatchAsync(string matchId)
    {
        RequireRole("Administrator", "Judge", "Referee", "Scorekeeper");
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        var match = await _matchService.StartMatchAsync(id, CurrentUserId);
        return McpJson.Success(new { match.Id, match.ActualStartTime, match.CurrentSetNumber });
    }

    [McpServerTool]
    [Description("Finishes a match.")]
    public async Task<string> FinishMatchAsync(string matchId)
    {
        RequireRole("Administrator", "Judge", "Referee", "Scorekeeper");
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        var match = await _matchService.FinishMatchAsync(id, CurrentUserId);
        return McpJson.Success(new { match.Id, match.IsFinished, match.HomeTeamScore, match.AwayTeamScore });
    }

    [McpServerTool]
    [Description("Assigns a referee or scorer to a match.")]
    public async Task<string> AssignMatchOfficialAsync(string matchId, string role, string name)
    {
        RequireRole("Administrator", "Judge");
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        if (string.IsNullOrWhiteSpace(name)) return McpJson.Error("name is required.");
        var match = role.Equals("referee", StringComparison.OrdinalIgnoreCase)
            ? await _matchService.AssignRefereeAsync(id, name, CurrentUserName)
            : role.Equals("scorer", StringComparison.OrdinalIgnoreCase)
                ? await _matchService.AssignScorerAsync(id, name, CurrentUserName)
                : null;
        return match == null ? McpJson.Error("role must be referee or scorer.") : McpJson.Success(new { match.Id, match.RefereeName, match.ScorerName });
    }

    [McpServerTool]
    [Description("Updates the scheduled start time for a match.")]
    public async Task<string> UpdateMatchTimeAsync(string matchId, DateTime scheduledTime)
    {
        RequireRole("Administrator", "Judge");
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        var match = await _matchService.UpdateTimeAsync(id, scheduledTime, CurrentUserName);
        return McpJson.Success(new { match.Id, match.ScheduledTime });
    }

    [McpServerTool]
    [Description("Retrieves the sets for a match.")]
    public async Task<string> GetMatchSetsAsync(string matchId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        var sets = await _matchService.GetMatchSetsAsync(id);
        return McpJson.Success(sets.Select(s => new { s.Id, s.SetNumber, s.HomeTeamScore, s.AwayTeamScore, s.IsFinished }));
    }

    [McpServerTool]
    [Description("Updates one set's score.")]
    public async Task<string> UpdateSetScoreAsync(string matchId, int setNumber, int homeScore, int awayScore)
    {
        RequireRole("Administrator", "Judge", "Referee", "Scorekeeper");
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        if (setNumber is < 1 or > 5 || homeScore < 0 || awayScore < 0) return McpJson.Error("Set number must be 1–5 and scores cannot be negative.");
        var set = await _matchService.UpdateSetScoreAsync(id, setNumber, homeScore, awayScore, CurrentUserId);
        return McpJson.Success(new { set.Id, set.SetNumber, set.HomeTeamScore, set.AwayTeamScore });
    }

    [McpServerTool]
    [Description("Creates a match in an existing tournament round.")]
    public async Task<string> CreateMatchAsync(string tournamentRoundId, string roundTemplateId, string homeTeamId, string awayTeamId, DateTime scheduledTime, string courtLocation = "Unassigned", string groupName = "")
    {
        RequireRole("Administrator", "Judge");
        if (!Guid.TryParse(tournamentRoundId, out var round) || !Guid.TryParse(roundTemplateId, out var template) || !Guid.TryParse(homeTeamId, out var home) || !Guid.TryParse(awayTeamId, out var away)) return McpJson.Error("All IDs must be GUIDs.");
        if (home == away) return McpJson.Error("Home and away teams must be different.");
        var match = new VolleyballRallyManager.Lib.Models.Match { TournamentRoundId = round, RoundTemplateId = template, HomeTeamId = home, AwayTeamId = away, ScheduledTime = scheduledTime, CourtLocation = string.IsNullOrWhiteSpace(courtLocation) ? "Unassigned" : courtLocation.Trim(), GroupName = groupName ?? string.Empty, CreatedBy = CurrentUserId };
        var created = await _matchService.CreateMatchAsync(match);
        return McpJson.Success(new { created.Id, created.MatchNumber, created.HomeTeamId, created.AwayTeamId, created.ScheduledTime });
    }

    [McpServerTool]
    [Description("Deletes a match by GUID.")]
    public async Task<string> DeleteMatchAsync(string matchId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        return McpJson.Success(new { matchId = id, deleted = await _matchService.DeleteMatchAsync(id) });
    }
}

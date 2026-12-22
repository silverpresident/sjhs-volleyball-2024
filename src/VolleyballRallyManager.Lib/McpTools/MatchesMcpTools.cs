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
    private readonly ITournamentRoundService _tournamentRoundService;
    private readonly ILogger<MatchesMcpTools> _logger;

    public MatchesMcpTools(
        IMatchService matchService,
        ITournamentRoundService tournamentRoundService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<MatchesMcpTools> logger) : base(httpContextAccessor)
    {
        _matchService = matchService;
        _tournamentRoundService = tournamentRoundService;
        _logger = logger;
    }


    [McpServerTool]
    [Description("Retrieves matches, optionally scoped to a tournament.")]
    public async Task<string> GetMatchesAsync(string? tournamentId = null)
    {
        RequireAuthenticated();
        _logger.LogInformation("MCP Tool get_matches invoked by user {User}", CurrentUserName);

        var matches = await _matchService.GetMatchesAsync();
        if (!string.IsNullOrWhiteSpace(tournamentId))
        {
            if (!Guid.TryParse(tournamentId, out var id)) return McpJson.Error("tournamentId must be a GUID.");
            matches = matches.Where(m => m.TournamentId == id).ToList();
        }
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
            match.ActualStartTime,
            match.RefereeName,
            match.ScorerName,
            match.IsDisputed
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
        var tournamentRound = await _tournamentRoundService.GetTournamentRoundByIdAsync(round);
        if (tournamentRound == null) return McpJson.Error("Tournament round not found.");
        if (tournamentRound.RoundTemplateId != template) return McpJson.Error("roundTemplateId does not belong to the specified tournament round.");

        var match = new VolleyballRallyManager.Lib.Models.Match { TournamentRoundId = round, RoundTemplateId = template, TournamentId = tournamentRound.TournamentId, DivisionId = tournamentRound.DivisionId, HomeTeamId = home, AwayTeamId = away, ScheduledTime = scheduledTime, CourtLocation = string.IsNullOrWhiteSpace(courtLocation) ? "Unassigned" : courtLocation.Trim(), GroupName = groupName ?? string.Empty, CreatedBy = CurrentUserId };
        var created = await _matchService.CreateMatchAsync(match);
        return McpJson.Success(new { created.Id, created.TournamentId, created.DivisionId, created.MatchNumber, created.HomeTeamId, created.AwayTeamId, created.ScheduledTime, created.CourtLocation });
    }

    [McpServerTool]
    [Description("Deletes a match by GUID.")]
    public async Task<string> DeleteMatchAsync(string matchId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        return McpJson.Success(new { matchId = id, deleted = await _matchService.DeleteMatchAsync(id) });
    }

    [McpServerTool, Description("Lists matches by state, optionally scoped to a tournament.")]
    public async Task<string> GetMatchesByStateAsync(string state, string? tournamentId = null)
    {
        RequireAuthenticated();
        var matches = state.ToLowerInvariant() switch
        {
            "inprogress" => await _matchService.GetInProgressMatchesAsync(),
            "finished" => await _matchService.GetFinishedMatchesAsync(),
            "disputed" => await _matchService.GetDisputedMatchesAsync(),
            _ => null
        };
        if (matches != null && !string.IsNullOrWhiteSpace(tournamentId))
        {
            if (!Guid.TryParse(tournamentId, out var id)) return McpJson.Error("tournamentId must be a GUID.");
            matches = matches.Where(m => m.TournamentId == id).ToList();
        }
        return matches == null ? McpJson.Error("state must be inProgress, finished, or disputed.") : McpJson.Success(matches.Select(ToMatchSummary));
    }

    [McpServerTool, Description("Gets timeline events for a match.")]
    public async Task<string> GetMatchUpdatesAsync(string matchId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        return McpJson.Success((await _matchService.GetMatchUpdatesAsync(id)).Select(u => new { u.Id, u.MatchId, u.Content, u.UpdateType, u.PreviousValue, u.NewValue, u.CreatedAt, u.CreatedBy }));
    }

    [McpServerTool, Description("Adds a note or event to a match timeline.")]
    public async Task<string> AddMatchUpdateAsync(string matchId, string content, string updateType = "Other")
    {
        RequireRole("Administrator", "Judge", "Referee", "Scorekeeper");
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        if (string.IsNullOrWhiteSpace(content) || !Enum.TryParse<VolleyballRallyManager.Lib.Models.UpdateType>(updateType, true, out var type)) return McpJson.Error("content is required and updateType must be valid.");
        var update = await _matchService.AddMatchUpdateAsync(new VolleyballRallyManager.Lib.Models.MatchUpdate { MatchId = id, Content = content, UpdateType = type, CreatedBy = CurrentUserId });
        return McpJson.Success(new { update.Id, update.MatchId, update.Content, update.UpdateType, update.CreatedAt });
    }

    [McpServerTool, Description("Checks team and court availability for a proposed schedule.")]
    public async Task<string> CheckMatchAvailabilityAsync(string homeTeamId, string awayTeamId, DateTime scheduledTime, string courtLocation)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(homeTeamId, out var home) || !Guid.TryParse(awayTeamId, out var away)) return McpJson.Error("Team IDs must be GUIDs.");
        var teamsAvailable = await _matchService.AreTeamsAvailableAsync(home, away, scheduledTime);
        var courtAvailable = await _matchService.IsCourtAvailableAsync(courtLocation, scheduledTime);
        return McpJson.Success(new { teamsAvailable, courtAvailable });
    }

    [McpServerTool, Description("Gets the current set for a match.")]
    public async Task<string> GetCurrentSetAsync(string matchId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        if (await _matchService.GetMatchAsync(id) == null) return McpJson.Error("Match not found.");
        var set = await _matchService.GetCurrentSetAsync(id);
        return McpJson.Success(set == null ? null : new { set.Id, set.SetNumber, set.HomeTeamScore, set.AwayTeamScore, set.IsFinished, set.IsLocked });
    }

    [McpServerTool, Description("Gets a specific set by match ID and set number without creating it.")]
    public async Task<string> GetMatchSetAsync(string matchId, int setNumber)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        if (setNumber is < 1 or > 5) return McpJson.Error("setNumber must be between 1 and 5.");
        var set = await _matchService.GetMatchSetAsync(id, setNumber);
        return set == null ? McpJson.Error("Set not found.") : McpJson.Success(new { set.Id, set.MatchId, set.SetNumber, set.HomeTeamScore, set.AwayTeamScore, set.IsFinished, set.IsLocked });
    }

    [McpServerTool, Description("Performs a set lifecycle action: finish, next, revert, or endMatch.")]
    public async Task<string> ApplySetActionAsync(string matchId, string action, int currentSetNumber)
    {
        RequireRole("Administrator", "Judge", "Referee", "Scorekeeper");
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        if (currentSetNumber is < 1 or > 5) return McpJson.Error("currentSetNumber must be between 1 and 5.");
        return action.ToLowerInvariant() switch
        {
            "finish" => SetResult(await _matchService.FinishSetAsync(id, currentSetNumber, CurrentUserId)),
            "next" => SetResult(await _matchService.StartNextSetAsync(id, CurrentUserId, currentSetNumber)),
            "revert" => SetResult(await _matchService.RevertToPreviousSetAsync(id, CurrentUserId, currentSetNumber)),
            "endmatch" => MatchResult(await _matchService.EndMatchAndLockSetsAsync(id, CurrentUserId)),
            _ => McpJson.Error("action must be finish, next, revert, or endMatch.")
        };
    }

    [McpServerTool, Description("Updates the scheduled time, court, referee, and scorer in one operation.")]
    public async Task<string> UpdateMatchDetailsAsync(string matchId, DateTime? scheduledTime = null, string? courtLocation = null, string? refereeName = null, string? scorerName = null)
    {
        RequireRole("Administrator", "Judge");
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        var m = await _matchService.UpdateMatchDetailsAsync(id, scheduledTime, courtLocation, refereeName, scorerName, CurrentUserId);
        return McpJson.Success(ToMatchSummary(m));
    }

    [McpServerTool, Description("Gets a specific set, creating it if absent.")]
    public async Task<string> GetOrCreateMatchSetAsync(string matchId, int setNumber)
    {
        RequireRole("Administrator", "Judge", "Referee", "Scorekeeper");
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        if (setNumber is < 1 or > 5) return McpJson.Error("setNumber must be between 1 and 5.");
        var set = await _matchService.GetOrCreateMatchSetAsync(id, setNumber, CurrentUserId);
        return McpJson.Success(new { set.Id, set.MatchId, set.SetNumber, set.HomeTeamScore, set.AwayTeamScore, set.IsFinished });
    }

    [McpServerTool, Description("Checks whether a match has been called to court.")]
    public async Task<string> IsMatchCalledToCourtAsync(string matchId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(matchId, out var id)) return McpJson.Error("matchId must be a GUID.");
        return McpJson.Success(new { matchId = id, called = await _matchService.IsCalledToCourt(id) });
    }

    [McpServerTool, Description("Resequences match numbers by scheduled time.")]
    public async Task<string> ResequenceMatchesByTimeAsync(string tournamentId, string? divisionId = null, string? roundId = null)
    {
        RequireRole("Administrator", "Judge");
        if (!Guid.TryParse(tournamentId, out var tid)) return McpJson.Error("tournamentId must be a GUID.");
        if (!Guid.TryParse(divisionId, out var did) && !string.IsNullOrEmpty(divisionId)) return McpJson.Error("divisionId must be a GUID.");
        if (!Guid.TryParse(roundId, out var rid) && !string.IsNullOrEmpty(roundId)) return McpJson.Error("roundId must be a GUID.");
        await _matchService.ResequenceByTimeAsync(tid, string.IsNullOrEmpty(divisionId) ? null : did, string.IsNullOrEmpty(roundId) ? null : rid);
        Guid? division = string.IsNullOrEmpty(divisionId) ? null : did;
        Guid? round = string.IsNullOrEmpty(roundId) ? null : rid;
        return McpJson.Success(new { tournamentId = tid, divisionId = division, roundId = round });
    }

    [McpServerTool, Description("Resequences matches in an explicitly supplied order.")]
    public async Task<string> ResequenceMatchesAsync(string tournamentId, List<string> orderedMatchIds)
    {
        RequireRole("Administrator", "Judge");
        if (!Guid.TryParse(tournamentId, out var tid)) return McpJson.Error("tournamentId must be a GUID.");
        var ids = new List<Guid>();
        foreach (var value in orderedMatchIds)
            if (!Guid.TryParse(value, out var id)) return McpJson.Error("Every orderedMatchIds entry must be a GUID."); else ids.Add(id);
        await _matchService.ResequenceMatchesAsync(tid, ids);
        return McpJson.Success(new { tournamentId = tid, count = ids.Count });
    }

    [McpServerTool, Description("Gets the most recent match updates across all matches.")]
    public async Task<string> GetRecentMatchUpdatesAsync(int count = 25)
    {
        RequireAuthenticated();
        count = Math.Clamp(count, 1, 100);
        var updates = await _matchService.GetRecentMatchUpdatesAsync(count);
        return McpJson.Success(updates.Select(u => new { u.Id, u.MatchId, u.Content, u.UpdateType, u.CreatedAt, u.CreatedBy }));
    }

    [McpServerTool, Description("Deletes every match in a tournament. Administrator access required; this cannot be undone.")]
    public async Task<string> DeleteAllTournamentMatchesAsync(string tournamentId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(tournamentId, out var id)) return McpJson.Error("tournamentId must be a GUID.");
        var deletedCount = await _matchService.DeleteAllMatchesByTournamentAsync(id);
        return McpJson.Success(new { tournamentId = id, deletedCount });
    }

    private static object ToMatchSummary(VolleyballRallyManager.Lib.Models.Match m) => new { m.Id, m.MatchNumber, m.HomeTeamId, m.AwayTeamId, m.HomeTeamScore, m.AwayTeamScore, m.IsFinished, m.IsDisputed, m.ScheduledTime, m.CourtLocation, m.RefereeName, m.ScorerName };
    private static string SetResult(VolleyballRallyManager.Lib.Models.MatchSet s) => McpJson.Success(new { s.Id, s.MatchId, s.SetNumber, s.HomeTeamScore, s.AwayTeamScore, s.IsFinished, s.IsLocked });
    private static string MatchResult(VolleyballRallyManager.Lib.Models.Match m) => McpJson.Success(ToMatchSummary(m));
}

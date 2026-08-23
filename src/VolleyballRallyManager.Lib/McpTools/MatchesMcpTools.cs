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
public class MatchesMcpTools
{
    private readonly IMatchService _matchService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<MatchesMcpTools> _logger;

    public MatchesMcpTools(
        IMatchService matchService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<MatchesMcpTools> logger)
    {
        _matchService = matchService;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    private string GetCurrentUser()
    {
        var user = _httpContextAccessor.HttpContext?.User?.Identity?.Name;
        return string.IsNullOrEmpty(user) ? "Anonymous" : user;
    }

    [McpServerTool]
    [Description("Retrieves all matches in the tournament system.")]
    public async Task<string> GetMatchesAsync()
    {
        _logger.LogInformation("MCP Tool get_matches invoked by user {User}", GetCurrentUser());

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

        return System.Text.Json.JsonSerializer.Serialize(resultList);
    }

    [McpServerTool]
    [Description("Retrieves detailed information for a specific match by ID.")]
    public async Task<string> GetMatchDetailsAsync(
        [Description("The unique GUID of the match.")] string matchId)
    {
        _logger.LogInformation("MCP Tool get_match_details invoked for {MatchId} by user {User}", matchId, GetCurrentUser());

        if (!Guid.TryParse(matchId, out var id))
        {
            return System.Text.Json.JsonSerializer.Serialize(new { error = "Invalid match GUID format." });
        }

        var match = await _matchService.GetMatchAsync(id);
        if (match == null)
        {
            return System.Text.Json.JsonSerializer.Serialize(new { error = "Match not found." });
        }

        return System.Text.Json.JsonSerializer.Serialize(new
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
        var currentUser = GetCurrentUser();
        _logger.LogInformation("MCP Tool update_match_score invoked by user {User} for match {MatchId}", currentUser, matchId);

        if (!Guid.TryParse(matchId, out var id))
        {
            return System.Text.Json.JsonSerializer.Serialize(new { error = "Invalid match GUID format." });
        }

        var match = await _matchService.UpdateMatchScoreAsync(id, homeScore, awayScore, currentUser);
        return System.Text.Json.JsonSerializer.Serialize(new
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
        var currentUser = GetCurrentUser();
        _logger.LogInformation("MCP Tool assign_court invoked by user {User} for match {MatchId}", currentUser, matchId);

        if (!Guid.TryParse(matchId, out var id))
        {
            return System.Text.Json.JsonSerializer.Serialize(new { error = "Invalid match GUID format." });
        }

        var match = await _matchService.UpdateLocationAsync(id, courtLocation, currentUser);
        return System.Text.Json.JsonSerializer.Serialize(new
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
        var currentUser = GetCurrentUser();
        _logger.LogInformation("MCP Tool dispute_match invoked by user {User} for match {MatchId}", currentUser, matchId);

        if (!Guid.TryParse(matchId, out var id))
        {
            return System.Text.Json.JsonSerializer.Serialize(new { error = "Invalid match GUID format." });
        }

        var match = await _matchService.RaiseDisputeAsync(id, currentUser);
        return System.Text.Json.JsonSerializer.Serialize(new
        {
            success = match != null,
            message = match != null ? "Match dispute registered." : "Failed to register dispute."
        });
    }
}

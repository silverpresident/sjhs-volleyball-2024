using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>
/// MCP Tools for Managing Tournament Rounds.
/// </summary>
public class TournamentRoundsMcpTools
{
    private readonly ITournamentRoundService _tournamentRoundService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<TournamentRoundsMcpTools> _logger;

    public TournamentRoundsMcpTools(
        ITournamentRoundService tournamentRoundService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<TournamentRoundsMcpTools> logger)
    {
        _tournamentRoundService = tournamentRoundService;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    private string GetCurrentUser()
    {
        var user = _httpContextAccessor.HttpContext?.User?.Identity?.Name;
        return string.IsNullOrEmpty(user) ? "Anonymous" : user;
    }

    [McpServerTool]
    [Description("Retrieves all tournament rounds for a tournament and optional division.")]
    public async Task<string> GetTournamentRoundsAsync(
        [Description("Tournament GUID.")] string tournamentId,
        [Description("Optional Division GUID.")] string? divisionId = null)
    {
        _logger.LogInformation("MCP Tool get_tournament_rounds invoked by user {User}", GetCurrentUser());

        if (!Guid.TryParse(tournamentId, out var tourneyGuid))
        {
            return System.Text.Json.JsonSerializer.Serialize(new { error = "Invalid tournament GUID format." });
        }

        Guid? divGuid = null;
        if (!string.IsNullOrEmpty(divisionId) && Guid.TryParse(divisionId, out var dGuid))
        {
            divGuid = dGuid;
        }

        var rounds = await _tournamentRoundService.GetTournamentRoundsAsync(tourneyGuid, divGuid);
        var result = rounds.Select(r => new
        {
            r.Id,
            r.TournamentId,
            r.DivisionId,
            r.RoundNumber,
            r.MatchGenerationStrategy,
            r.AdvancingTeamSelectionStrategy
        });

        return System.Text.Json.JsonSerializer.Serialize(result);
    }

    [McpServerTool]
    [Description("Gets details for a specific tournament round by ID.")]
    public async Task<string> GetTournamentRoundDetailsAsync(
        [Description("Tournament Round GUID.")] string roundId)
    {
        _logger.LogInformation("MCP Tool get_tournament_round_details invoked by user {User}", GetCurrentUser());

        if (!Guid.TryParse(roundId, out var rGuid))
        {
            return System.Text.Json.JsonSerializer.Serialize(new { error = "Invalid round GUID format." });
        }

        var round = await _tournamentRoundService.GetTournamentRoundByIdAsync(rGuid);
        if (round == null)
        {
            return System.Text.Json.JsonSerializer.Serialize(new { error = "Tournament round not found." });
        }

        return System.Text.Json.JsonSerializer.Serialize(new
        {
            round.Id,
            round.TournamentId,
            round.DivisionId,
            round.RoundNumber,
            round.MatchGenerationStrategy,
            round.AdvancingTeamSelectionStrategy
        });
    }

    [McpServerTool]
    [Description("Finalizes a tournament round, locking its results on behalf of the authenticated user.")]
    public async Task<string> FinalizeTournamentRoundAsync(
        [Description("Tournament Round GUID to finalize.")] string roundId)
    {
        var currentUser = GetCurrentUser();
        _logger.LogInformation("MCP Tool finalize_tournament_round invoked by user {User} for round {RoundId}", currentUser, roundId);

        if (!Guid.TryParse(roundId, out var rGuid))
        {
            return System.Text.Json.JsonSerializer.Serialize(new { error = "Invalid round GUID format." });
        }

        var result = await _tournamentRoundService.FinalizeRoundAsync(rGuid, currentUser);
        return System.Text.Json.JsonSerializer.Serialize(new
        {
            success = result != null,
            message = result != null ? "Tournament round finalized successfully." : "Failed to finalize tournament round."
        });
    }
}

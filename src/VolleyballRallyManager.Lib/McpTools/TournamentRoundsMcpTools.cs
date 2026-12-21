using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>
/// MCP Tools for Managing Tournament Rounds.
/// </summary>
public class TournamentRoundsMcpTools : McpToolBase
{
    private readonly ITournamentRoundService _tournamentRoundService;
    private readonly ILogger<TournamentRoundsMcpTools> _logger;

    public TournamentRoundsMcpTools(
        ITournamentRoundService tournamentRoundService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<TournamentRoundsMcpTools> logger) : base(httpContextAccessor)
    {
        _tournamentRoundService = tournamentRoundService;
        _logger = logger;
    }


    [McpServerTool]
    [Description("Retrieves all tournament rounds for a tournament and optional division.")]
    public async Task<string> GetTournamentRoundsAsync(
        [Description("Tournament GUID.")] string tournamentId,
        [Description("Optional Division GUID.")] string? divisionId = null)
    {
        _logger.LogInformation("MCP Tool get_tournament_rounds invoked by user {User}", CurrentUserName);

        if (!Guid.TryParse(tournamentId, out var tourneyGuid))
        {
            return McpJson.Error("Invalid tournament GUID format.");
        }

        Guid? divGuid = null;
        if (!string.IsNullOrEmpty(divisionId) && !Guid.TryParse(divisionId, out _))
            return McpJson.Error("divisionId must be a GUID when supplied.");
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

        return McpJson.Success(result);
    }

    [McpServerTool]
    [Description("Gets details for a specific tournament round by ID.")]
    public async Task<string> GetTournamentRoundDetailsAsync(
        [Description("Tournament Round GUID.")] string roundId)
    {
        _logger.LogInformation("MCP Tool get_tournament_round_details invoked by user {User}", CurrentUserName);

        if (!Guid.TryParse(roundId, out var rGuid))
        {
            return McpJson.Error("Invalid round GUID format.");
        }

        var round = await _tournamentRoundService.GetTournamentRoundByIdAsync(rGuid);
        if (round == null)
        {
            return McpJson.Error("Tournament round not found.");
        }

        return McpJson.Success(new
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
        var currentUser = CurrentUserId;
        _logger.LogInformation("MCP Tool finalize_tournament_round invoked by user {User} for round {RoundId}", currentUser, roundId);

        if (!Guid.TryParse(roundId, out var rGuid))
        {
            return McpJson.Error("Invalid round GUID format.");
        }

        var result = await _tournamentRoundService.FinalizeRoundAsync(rGuid, currentUser);
        return McpJson.Success(new
        {
            success = result != null,
            message = result != null ? "Tournament round finalized successfully." : "Failed to finalize tournament round."
        });
    }

    [McpServerTool]
    [Description("Assigns eligible teams to a tournament round using its configured strategy.")]
    public async Task<string> SelectRoundTeamsAsync(string roundId)
    {
        RequireRole("Administrator", "Judge");
        if (!Guid.TryParse(roundId, out var id)) return McpJson.Error("roundId must be a GUID.");
        var teams = await _tournamentRoundService.SelectTeamsForRoundAsync(id, CurrentUserName);
        return McpJson.Success(teams.Select(t => new { t.TeamId, t.SeedNumber, t.GroupName }));
    }

    [McpServerTool]
    [Description("Generates matches for a round using its configured strategy and supplied schedule.")]
    public async Task<string> GenerateRoundMatchesAsync(string roundId, DateTime startTime, int startingCourtNumber = 1, int numberOfCourts = 1, int matchTimeInterval = 30)
    {
        RequireRole("Administrator", "Judge");
        if (!Guid.TryParse(roundId, out var id)) return McpJson.Error("roundId must be a GUID.");
        if (startingCourtNumber < 1 || numberOfCourts < 1 || matchTimeInterval < 1) return McpJson.Error("Court numbers and match interval must be positive.");
        var matches = await _tournamentRoundService.GenerateMatchesForRoundAsync(id, startTime, startingCourtNumber, numberOfCourts, matchTimeInterval, CurrentUserName);
        return McpJson.Success(matches.Select(m => new { m.Id, m.MatchNumber, m.HomeTeamId, m.AwayTeamId, m.ScheduledTime, m.CourtLocation }));
    }

    [McpServerTool]
    [Description("Retrieves teams and matches in a tournament round.")]
    public async Task<string> GetRoundContentsAsync(string roundId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(roundId, out var id)) return McpJson.Error("roundId must be a GUID.");
        var round = await _tournamentRoundService.GetTournamentRoundByIdAsync(id);
        if (round == null) return McpJson.Error("Tournament round not found.");
        var teams = await _tournamentRoundService.GetRoundTeamsAsync(id);
        var matches = await _tournamentRoundService.GetRoundMatchesAsync(id);
        return McpJson.Success(new { teams = teams.Select(t => new { t.TeamId, t.SeedNumber, t.GroupName, t.Rank }), matches = matches.Select(m => new { m.Id, m.MatchNumber, m.HomeTeamId, m.AwayTeamId, m.HomeTeamScore, m.AwayTeamScore, m.IsFinished, m.ScheduledTime }) });
    }

    [McpServerTool]
    [Description("Reopens a finalized tournament round.")]
    public async Task<string> UnfinalizeTournamentRoundAsync(string roundId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(roundId, out var id)) return McpJson.Error("roundId must be a GUID.");
        var round = await _tournamentRoundService.UnfinalizeRoundAsync(id, CurrentUserName);
        return McpJson.Success(new { round.Id, round.IsFinished, round.IsLocked });
    }

    [McpServerTool]
    [Description("Creates the first round for a tournament division using the supplied round template and strategies.")]
    public async Task<string> CreateFirstTournamentRoundAsync(string tournamentId, string divisionId, string roundTemplateId, int advancingTeamsCount, string teamSelectionStrategy, string matchGenerationStrategy, string groupingStrategy, int groupingSize = 0)
    {
        RequireRole("Administrator", "Judge");
        if (!Guid.TryParse(tournamentId, out var tournament) || !Guid.TryParse(divisionId, out var division) || !Guid.TryParse(roundTemplateId, out var template)) return McpJson.Error("All IDs must be GUIDs.");
        if (!Enum.TryParse<TeamSelectionStrategy>(teamSelectionStrategy, true, out var selection) || !Enum.TryParse<MatchGenerationStrategy>(matchGenerationStrategy, true, out var generation) || !Enum.TryParse<GroupGenerationStrategy>(groupingStrategy, true, out var grouping)) return McpJson.Error("One or more round strategies are invalid.");
        if (advancingTeamsCount < 0 || groupingSize < 0) return McpJson.Error("Team counts cannot be negative.");
        var round = await _tournamentRoundService.CreateFirstRoundAsync(tournament, division, template, advancingTeamsCount, selection, generation, grouping, groupingSize, CurrentUserName);
        return McpJson.Success(new { round.Id, round.TournamentId, round.DivisionId, round.RoundNumber, round.MatchGenerationStrategy, round.AdvancingTeamSelectionStrategy });
    }

    [McpServerTool]
    [Description("Creates the next round after a completed tournament round.")]
    public async Task<string> CreateNextTournamentRoundAsync(string tournamentId, string divisionId, string roundTemplateId, string previousRoundId, int qualifyingTeamsCount, string qualifyingSelectionStrategy, int advancingTeamsCount, string advancingSelectionStrategy, string matchGenerationStrategy, string groupingStrategy, int groupingSize = 0, bool isPlayoff = false)
    {
        RequireRole("Administrator", "Judge");
        if (!Guid.TryParse(tournamentId, out var tournament) || !Guid.TryParse(divisionId, out var division) || !Guid.TryParse(roundTemplateId, out var template) || !Guid.TryParse(previousRoundId, out var previous)) return McpJson.Error("All IDs must be GUIDs.");
        if (!Enum.TryParse<TeamSelectionStrategy>(qualifyingSelectionStrategy, true, out var qualifying) || !Enum.TryParse<TeamSelectionStrategy>(advancingSelectionStrategy, true, out var advancing) || !Enum.TryParse<MatchGenerationStrategy>(matchGenerationStrategy, true, out var generation) || !Enum.TryParse<GroupGenerationStrategy>(groupingStrategy, true, out var grouping)) return McpJson.Error("One or more round strategies are invalid.");
        if (qualifyingTeamsCount < 0 || advancingTeamsCount < 0 || groupingSize < 0) return McpJson.Error("Team counts cannot be negative.");
        var round = await _tournamentRoundService.CreateNextRoundAsync(tournament, division, template, previous, qualifyingTeamsCount, qualifying, advancingTeamsCount, advancing, generation, grouping, groupingSize, isPlayoff, CurrentUserName);
        return McpJson.Success(new { round.Id, round.TournamentId, round.DivisionId, round.RoundNumber, round.MatchGenerationStrategy, round.AdvancingTeamSelectionStrategy });
    }
}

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
    private readonly IDivisionService _divisionService;
    private readonly IRanksService _ranksService;
    private readonly ILogger<TournamentsMcpTools> _logger;

    public TournamentsMcpTools(ITournamentService service, IDivisionService divisionService, IRanksService ranksService, IHttpContextAccessor accessor, ILogger<TournamentsMcpTools> logger) : base(accessor)
    {
        _service = service;
        _divisionService = divisionService;
        _ranksService = ranksService;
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

    [McpServerTool, Description("Updates the Markdown rules for a tournament. Requires the Administrator role.")]
    public async Task<string> UpdateTournamentRulesAsync(string tournamentId, string rulesMarkdown)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(tournamentId, out var id)) return McpJson.Error("tournamentId must be a GUID.");
        var tournament = await _service.GetTournamentByIdAsync(id);
        if (tournament == null) return McpJson.Error("Tournament not found.");
        tournament.RulesMarkdown = rulesMarkdown ?? string.Empty;
        tournament.UpdatedBy = CurrentUserId;
        tournament.UpdatedAt = DateTime.Now;
        await _service.UpdateTournamentAsync(tournament);
        _logger.LogInformation("MCP updated rules for tournament {TournamentId} by user {UserId}", id, CurrentUserId);
        return McpJson.Success(new { tournament.Id, tournament.Name, tournament.RulesMarkdown });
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
        var items = await _service.GetTournamentTeamAssignmentsAsync(id);
        return McpJson.Success(items.Select(t => new { t.TeamId, teamName = t.Team.Name, t.Team.School, t.DivisionId, divisionName = t.Division.Name, t.GroupName, t.SeedNumber, t.Rank }));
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

    [McpServerTool, Description("Gets tournament matches.")]
    public async Task<string> GetTournamentMatchesAsync(string tournamentId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(tournamentId, out var id)) return McpJson.Error("tournamentId must be a GUID.");
        var items = await _service.GetTournamentMatchesAsync(id);
        return McpJson.Success(items.Select(m => new { m.Id, m.MatchNumber, m.HomeTeamId, m.AwayTeamId, m.HomeTeamScore, m.AwayTeamScore, m.IsFinished, m.ScheduledTime, m.CourtLocation }));
    }

    [McpServerTool, Description("Gets a division leaderboard.")]
    public async Task<string> GetDivisionLeaderboardAsync(string divisionId, string? tournamentId = null)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(divisionId, out var id)) return McpJson.Error("divisionId must be a GUID.");
        Guid? tid = null;
        if (!string.IsNullOrWhiteSpace(tournamentId))
        {
            if (!Guid.TryParse(tournamentId, out var parsed)) return McpJson.Error("tournamentId must be a GUID.");
            tid = parsed;
        }
        else tid = (await _service.GetActiveTournamentAsync())?.Id;
        if (!tid.HasValue) return McpJson.Error("No active tournament. Supply tournamentId or activate a tournament.");
        var standings = await _service.GetDivisionLeaderboardAsync(id, tid);
        return McpJson.Success(standings.Select((entry, index) => new
        {
            rank = index + 1,
            teamId = entry.Team?.Id ?? entry.TeamId,
            teamName = entry.Team?.Name,
            school = entry.Team?.School,
            entry.MatchesPlayed,
            entry.Wins,
            entry.Draws,
            entry.Losses,
            entry.TotalPoints,
            entry.SetsFor,
            entry.SetsAgainst,
            entry.SetsDifference,
            entry.ScoreFor,
            entry.ScoreAgainst,
            entry.ScoreDifference
        }));
    }

    [McpServerTool, Description("Gets one team's non-playoff tournament statistics: W-L-D, points, sets, and score difference. Defaults to the active tournament.")]
    public async Task<string> GetTeamTournamentStatsAsync(string teamId, string? tournamentId = null)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(teamId, out var id)) return McpJson.Error("teamId must be a GUID.");
        Guid? tid = null;
        if (!string.IsNullOrWhiteSpace(tournamentId))
        {
            if (!Guid.TryParse(tournamentId, out var parsed)) return McpJson.Error("tournamentId must be a GUID.");
            tid = parsed;
        }
        else tid = (await _service.GetActiveTournamentAsync())?.Id;
        if (!tid.HasValue) return McpJson.Error("No active tournament. Supply tournamentId or activate a tournament.");
        var assignments = (await _service.GetTournamentTeamAssignmentsAsync(tid.Value)).Where(t => t.TeamId == id).ToList();
        if (assignments.Count == 0) return McpJson.Error("Team is not registered in that tournament.");
        return McpJson.Success(assignments.Select(t => new
        {
            teamId = t.TeamId, teamName = t.Team.Name, tournamentId = t.TournamentId,
            t.DivisionId, divisionName = t.Division.Name, t.GroupName, t.SeedNumber, t.Rank,
            t.MatchesPlayed, t.Wins, t.Losses, t.Draws, points = t.TotalPoints,
            t.SetsFor, t.SetsAgainst, t.SetsDifference, t.ScoreFor, t.ScoreAgainst, t.ScoreDifference
        }));
    }

    [McpServerTool, Description("Gets teams assigned to a division.")]
    public async Task<string> GetTeamsByDivisionAsync(string divisionId, string? tournamentId = null)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(divisionId, out var id)) return McpJson.Error("divisionId must be a GUID.");
        var division = await _divisionService.GetByIdAsync(id);
        if (division == null) return McpJson.Error("Division not found.");
        Guid? tid = null;
        if (!string.IsNullOrWhiteSpace(tournamentId))
        {
            if (!Guid.TryParse(tournamentId, out var parsed)) return McpJson.Error("tournamentId must be a GUID.");
            tid = parsed;
        }
        else tid = (await _service.GetActiveTournamentAsync())?.Id;
        if (!tid.HasValue) return McpJson.Error("No active tournament. Supply tournamentId or activate a tournament.");
        var teams = await _service.GetTeamsByDivisionAsync(division, tid);
        return McpJson.Success(teams.Select(t => new { t.Id, t.Name, t.School, t.Color, t.LogoUrl }));
    }

    [McpServerTool, Description("Recalculates a team's tournament statistics from match results.")]
    public async Task<string> RecalculateTeamStatisticsAsync(string teamId)
    {
        RequireRole("Administrator", "Judge");
        if (!Guid.TryParse(teamId, out var id)) return McpJson.Error("teamId must be a GUID.");
        await _service.RecalculateTeamStatisticsAsync(id);
        return McpJson.Success(new { teamId = id, recalculated = true });
    }

    [McpServerTool, Description("Recalculates statistics for every team in a tournament. Requires Administrator or Judge role.")]
    public async Task<string> RecalculateTournamentTeamStatisticsAsync(string tournamentId)
    {
        RequireRole("Administrator", "Judge");
        if (!Guid.TryParse(tournamentId, out var id)) return McpJson.Error("tournamentId must be a GUID.");
        var teams = await _service.GetTournamentTeamsAsync(id);
        var teamIds = teams.Select(t => t.Id).Distinct().ToList();
        foreach (var teamId in teamIds) await _service.RecalculateTeamStatisticsAsync(teamId);
        return McpJson.Success(new { tournamentId = id, teamCount = teamIds.Count, recalculated = true });
    }

    [McpServerTool, Description("Recalculates all team statistics and division ranks for a tournament. Requires Administrator or Judge role.")]
    public async Task<string> RefreshTournamentStatisticsAsync(string tournamentId)
    {
        RequireRole("Administrator", "Judge");
        if (!Guid.TryParse(tournamentId, out var id)) return McpJson.Error("tournamentId must be a GUID.");
        var teamIds = (await _service.GetTournamentTeamsAsync(id)).Select(t => t.Id).Distinct().ToList();
        foreach (var teamId in teamIds) await _service.RecalculateTeamStatisticsAsync(teamId);
        var divisions = await _service.GetTournamentDivisionsAsync(id);
        foreach (var division in divisions) await _ranksService.UpdateDivisionRanksAsync(id, division.Id);
        _logger.LogInformation("MCP user {UserId} refreshed statistics for tournament {TournamentId}: {TeamCount} teams and {DivisionCount} divisions", CurrentUserId, id, teamIds.Count, divisions.Count());
        return McpJson.Success(new { tournamentId = id, teamCount = teamIds.Count, divisionCount = divisions.Count(), refreshed = true });
    }

    [McpServerTool, Description("Updates division standings and ranks for one division or every division in a tournament. Requires Administrator or Judge role.")]
    public async Task<string> UpdateDivisionRanksAsync(string tournamentId, string? divisionId = null)
    {
        RequireRole("Administrator", "Judge");
        if (!Guid.TryParse(tournamentId, out var id)) return McpJson.Error("tournamentId must be a GUID.");
        List<VolleyballRallyManager.Lib.Models.Division> divisions;
        if (!string.IsNullOrWhiteSpace(divisionId))
        {
            if (!Guid.TryParse(divisionId, out var parsedDivisionId)) return McpJson.Error("divisionId must be a GUID.");
            divisions = (await _service.GetTournamentDivisionsAsync(id)).Where(d => d.Id == parsedDivisionId).ToList();
        }
        else divisions = (await _service.GetTournamentDivisionsAsync(id)).ToList();
        var results = new List<object>();
        foreach (var division in divisions)
        {
            var teams = await _ranksService.UpdateDivisionRanksAsync(id, division.Id);
            results.Add(new { divisionId = division.Id, divisionName = division.Name, teamCount = teams.Count,
                teams = teams.Select(t => new { teamId = t.TeamId, teamName = t.Team?.Name, t.Rank, t.MatchesPlayed, t.Wins, t.Draws, t.Losses, t.TotalPoints, t.RankingPoints, t.ScoreFor, t.ScoreAgainst, t.SetsFor, t.SetsAgainst, t.SetsDifference }) });
        }
        return McpJson.Success(new { tournamentId = id, divisions = results });
    }

    [McpServerTool, Description("Gets a tournament overview with its divisions, rounds, and teams.")]
    public async Task<string> GetTournamentDetailsAsync(string tournamentId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(tournamentId, out var id)) return McpJson.Error("tournamentId must be a GUID.");
        var d = await _service.GetTournamentDetailsAsync(id);
        return McpJson.Success(new
        {
            d.TournamentId,
            tournament = new { d.Tournament.Id, d.Tournament.Name, d.Tournament.TournamentDate, d.Tournament.IsActive },
            divisions = d.Divisions.Select(x => new { x.DivisionId, x.DivisionName, x.GroupNames, x.RoundsCount, x.TotalMatches, x.TeamCount, x.CompletedMatches }),
            rounds = d.Rounds,
            teams = d.Teams.Select(x => new { x.TeamId, teamName = x.Team?.Name, x.DivisionId, divisionName = x.Division?.Name, x.GroupName, x.SeedNumber, x.Rank, x.Wins, x.Losses, x.Draws, x.TotalPoints, x.SetsFor, x.SetsAgainst, x.ScoreFor, x.ScoreAgainst })
        });
    }

    [McpServerTool, Description("Gets a round summary by round ID.")]
    public async Task<string> GetTournamentRoundSummaryAsync(string roundId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(roundId, out var id)) return McpJson.Error("roundId must be a GUID.");
        var summary = await _service.GetTournamentRoundSummaryAsync(id);
        return summary == null ? McpJson.Error("Round not found.") : McpJson.Success(summary);
    }

    [McpServerTool, Description("Gets detailed tournament round information.")]
    public async Task<string> GetTournamentRoundDetailsAsync(string roundId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(roundId, out var id)) return McpJson.Error("roundId must be a GUID.");
        var details = await _service.GetTournamentRoundDetailsAsync(id);
        return details == null ? McpJson.Error("Round not found.") : McpJson.Success(details);
    }

    [McpServerTool, Description("Gets detailed information about one division in a tournament.")]
    public async Task<string> GetTournamentDivisionDetailsAsync(string tournamentId, string divisionId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(tournamentId, out var tid) || !Guid.TryParse(divisionId, out var did)) return McpJson.Error("Both IDs must be GUIDs.");
        var d = await _service.GetTournamentDivisionDetailsAsync(tid, did);
        return McpJson.Success(new
        {
            d.TournamentId, d.DivisionId,
            tournament = new { d.Tournament.Id, d.Tournament.Name, d.Tournament.TournamentDate, d.Tournament.IsActive },
            division = new { d.Division.Id, d.Division.Name, d.Division.ColorHex },
            stats = new { d.DivisionStats.GroupNames, d.DivisionStats.RoundsCount, d.DivisionStats.TotalMatches, d.DivisionStats.TeamCount, d.DivisionStats.CompletedMatches },
            rounds = d.Rounds,
            teams = d.Teams.Select(x => new { x.TeamId, teamName = x.Team?.Name, x.GroupName, x.SeedNumber, x.Rank, x.MatchesPlayed, x.Wins, x.Draws, x.Losses, x.TotalPoints, x.RankingPoints, x.SetsFor, x.SetsAgainst, x.SetsDifference, x.ScoreFor, x.ScoreAgainst, x.ScoreDifference })
        });
    }
}

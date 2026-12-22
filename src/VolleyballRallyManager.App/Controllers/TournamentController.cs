using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VolleyballRallyManager.App.Models;
using VolleyballRallyManager.Lib.Common;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;
using VolleyballRallyManager.Lib.Data;

namespace VolleyballRallyManager.App.Controllers;

public class TournamentController : Controller
{
    private readonly ILogger<TournamentController> _logger;
    private readonly IActiveTournamentService _activeTournamentService;
    private readonly IBulletinService _bulletinService;
    private readonly ITournamentAwardService _awardService;
    private readonly ApplicationDbContext _db;

    public TournamentController(IActiveTournamentService activeTournamentService, ILogger<TournamentController> logger, IBulletinService bulletinService, ITournamentAwardService awardService, ApplicationDbContext db)
    {
        _logger = logger;
        _activeTournamentService = activeTournamentService;
        _bulletinService = bulletinService;
        _awardService = awardService;
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var teamsByDivision = new Dictionary<string, int>();
        var activeTournament = await _activeTournamentService.GetActiveTournamentAsync();
        if (activeTournament != null)
        {
            var divisions = await _activeTournamentService.GetTournamentDivisionsAsync();

            foreach (var division in divisions)
            {
                teamsByDivision[division.Division.Name] = await _activeTournamentService.GetTournamentTeamsCountAsync(division.DivisionId);
            }
        }


//TODO remove unnecsary things
        var dashboard = new DashboardViewModel
        {
            TotalTeams = await _activeTournamentService.TeamCountAsync(),
            TotalMatches = await _activeTournamentService.MatchCountAsync(),
            MatchesInProgress = await _activeTournamentService.MatchCountAsync(MatchState.InProgress),
            DisputedMatches = await _activeTournamentService.MatchCountAsync(MatchState.Disputed),
            MatchesFinished = await _activeTournamentService.MatchCountAsync(MatchState.Finished),
            RecentMatches = await _activeTournamentService.RecentMatchesAsync(12),
            RecentBulletins = await _bulletinService.GetRecentAsync(5),
            TeamsByDivision = teamsByDivision,
            ActiveTournament = activeTournament
        };
        if (activeTournament != null)
        {
            dashboard.ActiveTournamentName = activeTournament.Name;
        }

        return View(dashboard);
    } 

    public async Task<IActionResult> Results()
    {
        var tournament = await _activeTournamentService.GetActiveTournamentAsync();
        if (tournament == null) return View(new TournamentResultsViewModel());
        var rounds = await _db.TournamentRounds.AsNoTracking()
            .Where(r => r.TournamentId == tournament.Id && r.IsFinished)
            .Include(r => r.Round).Include(r => r.Division)
            .Include(r => r.TournamentRoundTeams).ThenInclude(t => t.Team)
            .OrderByDescending(r => r.RoundNumber).ThenByDescending(r => r.IsPlayoff).ThenBy(r => r.Division.Name)
            .ToListAsync();
        var recent = rounds.FirstOrDefault();
        var hasGroups = recent?.GroupingStrategy != GroupGenerationStrategy.NoGroup
            && recent?.TournamentRoundTeams.Any(t => !string.IsNullOrWhiteSpace(t.GroupName)) == true;
        var standings = recent == null ? [] : hasGroups
            ? recent.TournamentRoundTeams
                .Where(t => !string.IsNullOrWhiteSpace(t.GroupName))
                .GroupBy(t => t.GroupName)
                .OrderBy(g => g.Key)
                .Select(g => g.OrderBy(t => t.Rank > 0 ? t.Rank : int.MaxValue)
                    .ThenByDescending(t => t.Points).ThenByDescending(t => t.ScoreDifference)
                    .ThenByDescending(t => t.ScoreFor).First())
                .ToList()
            : recent.TournamentRoundTeams.OrderBy(t => t.Rank > 0 ? t.Rank : int.MaxValue)
                .ThenByDescending(t => t.Points).ThenByDescending(t => t.ScoreDifference)
                .ThenByDescending(t => t.ScoreFor).Take(3).ToList();
        return View(new TournamentResultsViewModel
        {
            Tournament = tournament,
            Awards = await _awardService.GetPublishedForTournamentAsync(tournament.Id),
            MostRecentRound = recent,
            RecentRoundHasGroups = hasGroups,
            RecentTopTeams = standings,
            EarlierRoundWinners = rounds.Skip(1).Select(r => (r, r.TournamentRoundTeams.OrderBy(t => t.Rank > 0 ? t.Rank : int.MaxValue).ThenByDescending(t => t.Points).FirstOrDefault())).ToList()
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

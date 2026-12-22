using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VolleyballRallyManager.App.Models;
using VolleyballRallyManager.Lib.Common;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.App.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class HomeController : Controller
    {
        private readonly IBulletinService _bulletinService;
        private readonly ITeamService _teamService;
        private readonly IActiveTournamentService _activeTournamentService;

        public HomeController(
            IBulletinService bulletinService,
            ITeamService teamService,
            IActiveTournamentService activeTournamentService)
        {
            _bulletinService = bulletinService;
            _teamService = teamService;
            _activeTournamentService = activeTournamentService;
        }

        public async Task<IActionResult> Index()
        {
         
            // Get teams count
            var teams = await _teamService.GetTeamsAsync();
            var totalTeams = teams.Count();

            // Get teams by division
            var teamsByDivision = new Dictionary<string, int>();
            var divisions = await _activeTournamentService.GetTournamentDivisionsAsync();
            foreach (var division in divisions)
            {
                teamsByDivision[division.Division.Name] = await _activeTournamentService.GetTournamentTeamsCountAsync(division.DivisionId);
            }

            var viewModel = new DashboardViewModel
            {
                TotalTeams = totalTeams,

                TotalMatches = await _activeTournamentService.MatchCountAsync(),
                MatchesInProgress = await _activeTournamentService.MatchCountAsync(MatchState.InProgress),
                DisputedMatches = await _activeTournamentService.MatchCountAsync(MatchState.Disputed),
                MatchesFinished = await _activeTournamentService.MatchCountAsync(MatchState.Finished),
                RecentMatches = await _activeTournamentService.RecentMatchesAsync(),
                RecentBulletins = await _bulletinService.GetRecentAsync(5),
                TeamsByDivision = teamsByDivision
            };

            return View(viewModel);
        }

        public IActionResult Help()
        {
            return View();
        }
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VolleyballRallyManager.App.Models;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;
using Markdig;

namespace VolleyballRallyManager.App.Areas.Admin.Controllers
{
    [Authorize]
    [Area("Admin")]
    public class TournamentController : Controller
    {
        private readonly ITournamentService _tournamentService;
        private readonly ILogger<TournamentController> _logger;
        public TournamentController(ITournamentService tournamentService, ILogger<TournamentController> logger)
        {
            _tournamentService = tournamentService;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var tournaments = await _tournamentService.GetAllTournamentsAsync();
            return View(tournaments);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Tournament tournament)
        {
            if (ModelState.IsValid)
            {
                await _tournamentService.CreateTournamentAsync(tournament);
                return RedirectToAction(nameof(Index));
            }
            return View(tournament);
        }

        public async Task<IActionResult> Details(Guid id)
        {
            var tournament = await _tournamentService.GetTournamentByIdAsync(id);
            if (tournament == null)
            {
                return NotFound();
            }

            TournamentDetailsViewModel viewModel = await _tournamentService.GetTournamentDetailsAsync(tournament.Id);
            return View(viewModel);
        }

        public async Task<IActionResult> Edit(Guid id)
        {
            var tournament = await _tournamentService.GetTournamentByIdAsync(id);
            if (tournament == null)
            {
                return NotFound();
            }
            return View(tournament);
        }

        public async Task<IActionResult> Rules(Guid id)
        {
            var tournament = await _tournamentService.GetTournamentByIdAsync(id);
            if (tournament == null) return NotFound();

            return View(new TournamentRulesViewModel
            {
                TournamentId = tournament.Id,
                TournamentName = tournament.Name,
                RulesMarkdown = tournament.RulesMarkdown,
                RulesHtml = Markdown.ToHtml(tournament.RulesMarkdown ?? string.Empty)
            });
        }

        public async Task<IActionResult> EditRules(Guid id)
        {
            var tournament = await _tournamentService.GetTournamentByIdAsync(id);
            if (tournament == null) return NotFound();
            return View(new EditTournamentRulesViewModel
            {
                TournamentId = tournament.Id,
                TournamentName = tournament.Name,
                RulesMarkdown = tournament.RulesMarkdown
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRules(EditTournamentRulesViewModel model)
        {
            var tournament = await _tournamentService.GetTournamentByIdAsync(model.TournamentId);
            if (tournament == null) return NotFound();
            if (!ModelState.IsValid)
            {
                model.TournamentName = tournament.Name;
                return View(model);
            }

            try
            {
                tournament.RulesMarkdown = model.RulesMarkdown ?? string.Empty;
                tournament.UpdatedAt = DateTime.Now;
                tournament.UpdatedBy = User.Identity?.Name ?? tournament.UpdatedBy;
                await _tournamentService.UpdateTournamentAsync(tournament);
                return RedirectToAction(nameof(Rules), new { id = tournament.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update rules for tournament {TournamentId}", model.TournamentId);
                ModelState.AddModelError(string.Empty, "Could not save the tournament rules.");
                model.TournamentName = tournament.Name;
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Tournament tournament)
        {
            if (ModelState.IsValid)
            {
                await _tournamentService.UpdateTournamentAsync(tournament);
                return RedirectToAction(nameof(Index));
            }
            return View(tournament);
        }

        public async Task<IActionResult> SetActive(Guid id)
        {
            await _tournamentService.SetActiveTournamentAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}

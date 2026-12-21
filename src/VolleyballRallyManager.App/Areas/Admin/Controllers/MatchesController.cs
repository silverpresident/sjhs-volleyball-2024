using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VolleyballRallyManager.App.Areas.Admin.Models;
using VolleyballRallyManager.App.Models;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.App.Areas.Admin.Controllers
{
    [Authorize]
    [Area("Admin")]
    public class MatchesController : Controller
    {

        private readonly IActiveTournamentService _activeTournamentService;
        private readonly IMatchService _matchService;
        private readonly IRoundService _roundService;
        private readonly ITournamentRoundService _tournamentRoundService;

        private readonly ILogger<MatchesController> _logger;

        public MatchesController(ILogger<MatchesController> logger, IActiveTournamentService activeTournamentService, IMatchService matchService, IRoundService roundService, ITournamentRoundService tournamentRoundService)
        {
            _activeTournamentService = activeTournamentService;
            _logger = logger;
            _matchService = matchService;
            _roundService = roundService;
            _tournamentRoundService = tournamentRoundService;
        }

        // GET: Admin/Matches
        public async Task<IActionResult> Index(Guid? RoundId, Guid? divisionId)
        {
            //ViewBag.TournamentRoundId = null;
            List<Match> matches;
            var activeTournament = await _activeTournamentService.GetActiveTournamentAsync();
            if (RoundId.HasValue){
                var round = await _roundService.GetRoundByIdAsync(RoundId.Value);
                if (round == null){
                    var tournamentRound = await _activeTournamentService.GetTournamentRoundAsync(RoundId.Value);
                    if (tournamentRound != null)
                    {
                        divisionId = tournamentRound.DivisionId;
                        RoundId = tournamentRound.RoundTemplateId;
                    }
                }
                var matchesEnumerable = await _activeTournamentService.GetMatchesAsync(divisionId, RoundId);
                matches = matchesEnumerable.ToList();
            } else
            {
                var matchesEnumerable = await _activeTournamentService.GetMatchesAsync();
                matches = matchesEnumerable.ToList();
            }
            
            ViewBag.IsMultiDay = activeTournament?.IsMultiDay;
            
            return View(matches);
        }

        // GET: Admin/Matches/Details/5
        public async Task<IActionResult> Details(Guid? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }

            var match = await _matchService.GetMatchAsync(id.Value);
            if (match == null)
            {
                return NotFound();
            }

            var sets = await _matchService.GetMatchSetsAsync(id.Value);
            var updates = await _matchService.GetMatchUpdatesAsync(id.Value);

            var viewModel = new MatchDetailsViewModel
            {
                Match = match,
                Sets = sets,
                Updates = updates
            };

            return View(viewModel);
        }

        // GET: Admin/Matches/Assign/5
        public async Task<IActionResult> Assign(Guid? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }

            var match = await _matchService.GetMatchAsync(id.Value);
            if (match == null)
            {
                return NotFound();
            }

            var viewModel = new MatchAssignViewModel
            {
                MatchId = match.Id,
                MatchNumber = match.MatchNumber,
                DivisionName = match.Division?.Name ?? "N/A",
                RoundName = match.Round?.Name ?? "N/A",
                HomeTeamName = match.HomeTeam?.Name ?? "Unknown",
                AwayTeamName = match.AwayTeam?.Name ?? "Unknown",
                ScheduledTime = match.ScheduledTime,
                CourtLocation = match.CourtLocation,
                RefereeName = match.RefereeName,
                ScorerName = match.ScorerName
            };

            return View(viewModel);
        }

        // POST: Admin/Matches/Assign/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(Guid id, MatchAssignViewModel model)
        {
            if (id != model.MatchId)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                await _matchService.UpdateMatchDetailsAsync(
                    model.MatchId,
                    model.ScheduledTime,
                    model.CourtLocation,
                    model.RefereeName,
                    model.ScorerName,
                    User.Identity?.Name ?? "admin"
                );

                TempData["SuccessMessage"] = "Match details updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error updating match: {ex.Message}");
                return View(model);
            }
        }

        // GET: Admin/Matches/Update/5
        public async Task<IActionResult> Update(Guid? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }

            var match = await _matchService.GetMatchAsync(id.Value);
            if (match == null)
            {
                return NotFound();
            }

            var viewModel = new MatchUpdateViewModel
            {
                MatchId = match.Id,
                MatchNumber = match.MatchNumber,
                DivisionName = match.Division?.Name ?? "N/A",
                RoundName = match.Round?.Name ?? "N/A",
                CourtLocation = match.CourtLocation ?? "N/A",
                RefereeName = match.RefereeName,
                ScorerName = match.ScorerName,
                HomeTeamName = match.HomeTeam?.Name ?? "Unknown",
                AwayTeamName = match.AwayTeam?.Name ?? "Unknown"
            };

            return View(viewModel);
        }

        // POST: Admin/Matches/Update/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(Guid id, MatchUpdateViewModel model)
        {
            if (id != model.MatchId)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var update = new MatchUpdate
                {
                    MatchId = model.MatchId,
                    UpdateType = model.UpdateType,
                    Content = model.Comment
                };

                await _matchService.AddMatchUpdateAsync(update);

                TempData["SuccessMessage"] = "Match update added successfully.";
                return RedirectToAction(nameof(Details), new { id = model.MatchId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding match update for match {MatchId}", model.MatchId);
                ModelState.AddModelError("", $"Error adding update: {ex.Message}");
                return View(model);
            }
        }

        // GET: Admin/Matches/Scorer/5
        public async Task<IActionResult> Scorer(Guid? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }

            var match = await _matchService.GetMatchAsync(id.Value);
            if (match == null)
            {
                return NotFound();
            }

            var sets = await _matchService.GetMatchSetsAsync(id.Value);
            var recentUpdates = await _matchService.GetMatchUpdatesAsync(id.Value);

            var viewModel = new MatchScorerViewModel
            {
                MatchId = match.Id,
                MatchNumber = match.MatchNumber,
                HomeTeamName = match.HomeTeam?.Name ?? "Unknown",
                HomeTeamId = match.HomeTeamId,
                AwayTeamName = match.AwayTeam?.Name ?? "Unknown",
                AwayTeamId = match.AwayTeamId,
                CourtLocation = match.CourtLocation,
                CurrentSetNumber = match.CurrentSetNumber,
                IsFinished = match.IsFinished,
                IsDisputed = match.IsDisputed,
                ActualStartTime = match.ActualStartTime,
                Sets = sets.Select(s => new MatchSetDto
                {
                    SetNumber = s.SetNumber,
                    HomeTeamScore = s.HomeTeamScore,
                    AwayTeamScore = s.AwayTeamScore,
                    IsFinished = s.IsFinished,
                    IsLocked = s.IsLocked
                }).ToList(),
                RecentUpdates = recentUpdates.Take(15).ToList()
            };

            return View(viewModel);
        }

        // GET: Admin/Matches/Finalize/5
        public async Task<IActionResult> Finalize(Guid? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }

            var match = await _matchService.GetMatchAsync(id.Value);
            if (match == null)
            {
                return NotFound();
            }

            var sets = await _matchService.GetMatchSetsAsync(id.Value);

            var viewModel = new MatchFinalizeViewModel
            {
                MatchId = match.Id,
                MatchNumber = match.MatchNumber,
                DivisionName = match.Division?.Name ?? "N/A",
                RoundName = match.Round?.Name ?? "N/A",
                CourtLocation = match.CourtLocation ?? "N/A",
                RefereeName = match.RefereeName,
                ScorerName = match.ScorerName,
                HomeTeamName = match.HomeTeam?.Name ?? "Unknown",
                AwayTeamName = match.AwayTeam?.Name ?? "Unknown",
                HomeTeamScore = match.HomeTeamScore,
                AwayTeamScore = match.AwayTeamScore,
                IsFinished = match.IsFinished,
                IsDisputed = match.IsDisputed,
                IsLocked = match.IsLocked,
                HasSets = sets.Any()
            };

            return View(viewModel);
        }

        // POST: Admin/Matches/Finalize/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Finalize(Guid id, MatchFinalizeViewModel model)
        {
            if (id != model.MatchId)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var match = await _matchService.GetMatchAsync(model.MatchId);
                if (match == null)
                {
                    return NotFound();
                }

                match.IsFinished = model.IsFinished;
                match.IsDisputed = model.IsDisputed;
                match.IsLocked = model.IsLocked;

                var sets = await _matchService.GetMatchSetsAsync(model.MatchId);
                if (sets.Any())
                {
                    match.HomeTeamScore = sets.Count(s => s.HomeTeamScore > s.AwayTeamScore);
                    match.AwayTeamScore = sets.Count(s => s.AwayTeamScore > s.HomeTeamScore);
                }
                else
                {
                    match.HomeTeamScore = model.HomeTeamScore;
                    match.AwayTeamScore = model.AwayTeamScore;
                }

                await _matchService.UpdateMatchAsync(match);

                int totalHomePoints = sets.Any() ? sets.Sum(s => s.HomeTeamScore) : match.HomeTeamScore;
                int totalAwayPoints = sets.Any() ? sets.Sum(s => s.AwayTeamScore) : match.AwayTeamScore;

                var update = new MatchUpdate
                {
                    MatchId = model.MatchId,
                    CreatedBy = User.Identity?.Name ?? "admin",
                    UpdateType = UpdateType.MatchFinished,
                    Content = $"Match ended. Final score: {match.HomeTeamScore}-{match.AwayTeamScore} sets (Points: {totalHomePoints}-{totalAwayPoints})"
                };
                await _matchService.AddMatchUpdateAsync(update);

                TempData["SuccessMessage"] = "Match finalized successfully.";
                return RedirectToAction(nameof(Details), new { id = model.MatchId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error finalizing match {MatchId}", model.MatchId);
                ModelState.AddModelError("", $"Error finalizing match: {ex.Message}");
                return View(model);
            }
        }

        // POST: Admin/Matches/AddSet
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSet(Guid matchId)
        {
            var match = await _matchService.GetMatchAsync(matchId);
            if (match == null) return NotFound();

            var sets = await _matchService.GetMatchSetsAsync(matchId);
            int nextSet = sets.Any() ? sets.Max(s => s.SetNumber) + 1 : 1;
            var userName = User.Identity?.Name ?? "admin";

            await _matchService.GetOrCreateMatchSetAsync(matchId, nextSet, userName);

            TempData["SuccessMessage"] = $"Set {nextSet} added.";
            return RedirectToAction(nameof(Details), new { id = matchId });
        }

        // GET: Admin/Matches/EditSet/5?setNumber=1
        public async Task<IActionResult> EditSet(Guid? id, int? setNumber)
        {
            if (!id.HasValue || !setNumber.HasValue)
            {
                return NotFound();
            }

            var match = await _matchService.GetMatchAsync(id.Value);
            if (match == null)
            {
                return NotFound();
            }

            var sets = await _matchService.GetMatchSetsAsync(id.Value);
            var set = sets.FirstOrDefault(s => s.SetNumber == setNumber.Value);
            
            if (set == null)
            {
                return NotFound();
            }

            var viewModel = new MatchSetEditViewModel
            {
                MatchId = match.Id,
                SetNumber = set.SetNumber,
                HomeTeamScore = set.HomeTeamScore,
                AwayTeamScore = set.AwayTeamScore,
                IsFinished = set.IsFinished,
                IsLocked = set.IsLocked,
                HomeTeamName = match.HomeTeam?.Name ?? "Unknown",
                AwayTeamName = match.AwayTeam?.Name ?? "Unknown"
            };

            return View(viewModel);
        }

        // POST: Admin/Matches/EditSet/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditSet(Guid id, MatchSetEditViewModel model)
        {
            if (id != model.MatchId)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var userName = User.Identity?.Name ?? "admin";
                await _matchService.UpdateSetScoreAsync(model.MatchId, model.SetNumber, model.HomeTeamScore, model.AwayTeamScore, userName);

                var sets = await _matchService.GetMatchSetsAsync(model.MatchId);
                var set = sets.FirstOrDefault(s => s.SetNumber == model.SetNumber);
                if (set != null)
                {
                    set.IsFinished = model.IsFinished;
                    set.IsLocked = model.IsLocked;
                    set.UpdatedBy = userName;
                    await _matchService.UpdateMatchSetAsync(set);
                }

                var match = await _matchService.GetMatchAsync(model.MatchId);
                if (match != null && sets.Any())
                {
                    match.HomeTeamScore = sets.Count(s => s.HomeTeamScore > s.AwayTeamScore);
                    match.AwayTeamScore = sets.Count(s => s.AwayTeamScore > s.HomeTeamScore);
                    await _matchService.UpdateMatchAsync(match);
                }

                TempData["SuccessMessage"] = "Set updated successfully.";
                return RedirectToAction(nameof(Details), new { id = model.MatchId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating set {SetNumber} for match {MatchId}", model.SetNumber, model.MatchId);
                ModelState.AddModelError("", $"Error updating set: {ex.Message}");
                return View(model);
            }
        }

        // GET: Admin/Matches/Create
        public async Task<IActionResult> Create()
        {
            var tournament = await _activeTournamentService.GetActiveTournamentAsync();
            if (tournament is null)
            {
                TempData["ErrorMessage"] = "Create or activate a tournament before adding matches.";
                return RedirectToAction(nameof(Index));
            }

            var teams = await _activeTournamentService.GetAvailableTeamsAsync();
            var rounds = (await _roundService.GetAllRoundsAsync()).OrderBy(r => r.Sequence).ToList();
            
            // Calculate default scheduled time: 15 minutes after last match or tournament date
            var lastMatch = (await _matchService.GetMatchesAsync())
                .Where(m => m.TournamentId == tournament.Id)
                .OrderByDescending(m => m.ScheduledTime)
                .FirstOrDefault();
            
            DateTime defaultScheduledTime;
            if (lastMatch != null)
            {
                defaultScheduledTime = lastMatch.ScheduledTime.AddMinutes(15);
            }
            else
            {
                defaultScheduledTime = tournament.TournamentDate.AddMinutes(15);
            }

            ViewData["AwayTeamId"] = new SelectList(teams, "Id", "Name");
            ViewData["HomeTeamId"] = new SelectList(teams, "Id", "Name");
            ViewData["Rounds"] = new SelectList(rounds, "Id", "Name");
            ViewData["DefaultScheduledTime"] = defaultScheduledTime.ToString("yyyy-MM-ddTHH:mm");
            
            return View();
        }

        // POST: Admin/Matches/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,RoundTemplateId,TournamentRoundId,HomeTeamId,AwayTeamId,ScheduledTime,CourtLocation,RefereeName,ScorerName,GroupName")] Match match)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var tournament = await _activeTournamentService.GetActiveTournamentAsync();
                    if (tournament is null)
                    {
                        TempData["ErrorMessage"] = "Create or activate a tournament before adding matches.";
                        return RedirectToAction(nameof(Index));
                    }

                    match.TournamentId = tournament.Id;
                    
                    // Get the division from the home team
                    var homeTeam = (await _activeTournamentService.GetTournamentTeamsAsync(Guid.Empty))
                        .FirstOrDefault(ttd => ttd.TeamId == match.HomeTeamId);
                    
                    if (homeTeam != null)
                    {
                        match.DivisionId = homeTeam.DivisionId;
                        if (match.TournamentRoundId == Guid.Empty && match.RoundTemplateId != Guid.Empty)
                        {
                    var roundsForDivision = await _tournamentRoundService.GetTournamentRoundsAsync(tournament.Id, match.DivisionId);
                            var tr = roundsForDivision.FirstOrDefault(r => r.RoundTemplateId == match.RoundTemplateId);
                            if (tr != null)
                            {
                                match.TournamentRoundId = tr.Id;
                            }
                        }
                    }

                    // Get next match number
                    var lastMatchNumber = (await _matchService.GetMatchesAsync())
                        .Where(m => m.TournamentId == tournament.Id)
                        .Select(m => (int?)m.MatchNumber).Max() ?? 0;
                    
                    match.MatchNumber = lastMatchNumber + 1;
                    match.CreatedBy = User.Identity?.Name ?? "admin";
                    match.UpdatedBy = User.Identity?.Name ?? "admin";
                    
                    await _matchService.CreateMatchAsync(match);
                    
                    TempData["SuccessMessage"] = "Match created successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating match");
                    ModelState.AddModelError("", $"Error creating match: {ex.Message}");
                }
            }
            
            var teams = await _activeTournamentService.GetAvailableTeamsAsync();
            var rounds = (await _roundService.GetAllRoundsAsync()).OrderBy(r => r.Sequence).ToList();
            
            ViewData["AwayTeamId"] = new SelectList(teams, "Id", "Name", match.AwayTeamId);
            ViewData["HomeTeamId"] = new SelectList(teams, "Id", "Name", match.HomeTeamId);
            ViewData["Rounds"] = new SelectList(rounds, "Id", "Name", match.RoundTemplateId);
            
            return View(match);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResequenceByTime(Guid? RoundId, Guid? divisionId)
        {
            var tournament = await _activeTournamentService.GetActiveTournamentAsync();
            if (tournament != null)
            {
                await _matchService.ResequenceByTimeAsync(tournament.Id, divisionId, RoundId);
                TempData["SuccessMessage"] = "Matches resequenced successfully by time and court.";
            }
            return RedirectToAction(nameof(Index), new { RoundId = RoundId, divisionId = divisionId });
        }

        // GET: Admin/Matches/BatchEdit
        public async Task<IActionResult> BatchEdit(Guid? RoundId, Guid? divisionId)
        {
            var activeTournament = await _activeTournamentService.GetActiveTournamentAsync();
            var matchesEnumerable = await _activeTournamentService.GetMatchesAsync(divisionId, RoundId);
            var matches = matchesEnumerable.OrderBy(m => m.MatchNumber).ToList();

            ViewBag.RoundId = RoundId;
            ViewBag.DivisionId = divisionId;
            return View(matches);
        }

        // POST: Admin/Matches/BatchEdit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BatchEdit(List<MatchBatchEditItem> matches, Guid? RoundId, Guid? divisionId)
        {
            if (matches != null && matches.Any())
            {
                foreach (var item in matches)
                {
                    var dbMatch = await _matchService.GetMatchAsync(item.Id);
                    if (dbMatch != null)
                    {
                        dbMatch.MatchNumber = item.MatchNumber;
                        dbMatch.ScheduledTime = item.ScheduledTime;
                        dbMatch.CourtLocation = item.CourtLocation;
                        dbMatch.GroupName = item.GroupName;
                        dbMatch.UpdatedBy = User.Identity?.Name ?? "admin";
                        await _matchService.UpdateMatchAsync(dbMatch);
                    }
                }
                TempData["SuccessMessage"] = "Matches schedule and sequence updated successfully.";
            }
            return RedirectToAction(nameof(Index), new { RoundId = RoundId, divisionId = divisionId });
        }

        // GET: Admin/Matches/Edit/5
        public async Task<IActionResult> Edit(Guid? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var match = await _matchService.GetMatchAsync(id.Value);
            if (match == null)
            {
                return NotFound();
            }
            
            var teams = await _activeTournamentService.GetAvailableTeamsAsync();
            var rounds = (await _roundService.GetAllRoundsAsync()).OrderBy(r => r.Sequence).ToList();
            
            ViewData["AwayTeamId"] = new SelectList(teams, "Id", "Name", match.AwayTeamId);
            ViewData["HomeTeamId"] = new SelectList(teams, "Id", "Name", match.HomeTeamId);
            ViewData["Rounds"] = new SelectList(rounds, "Id", "Name", match.RoundTemplateId);
            
            return View(match);
        }

        // POST: Admin/Matches/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, [Bind("Id,ScheduledTime,ActualStartTime,CourtLocation,RefereeName,ScorerName,HomeTeamScore,AwayTeamScore,IsLocked,IsDisputed,IsFinished")] MatchEditViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }
            var match = await _matchService.GetMatchAsync(id);
            if (match == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {


                        match.IsDisputed = model.IsDisputed;
                    match.IsFinished = model.IsFinished;
                    match.IsLocked = model.IsLocked;
                    match.AwayTeamScore = model.AwayTeamScore;
                    match.HomeTeamScore = model.HomeTeamScore;
                    match.ScorerName = model.ScorerName;
                    match.RefereeName = model.RefereeName;
                    match.CourtLocation = model.CourtLocation;
                    match.ScheduledTime = model.ScheduledTime;
                    match.ActualStartTime = model.ActualStartTime;
                    match.UpdatedBy = User.Identity?.Name ?? "admin";
                    match.UpdatedAt = DateTime.Now;
                    
                    await _matchService.UpdateMatchAsync(match);
                    TempData["SuccessMessage"] = "Match updated successfully.";
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    if (!await MatchExists(match.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        _logger.LogError(ex, "Concurrency error updating match {MatchId}", match.Id);
                        throw;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating match {MatchId}", match.Id);
                    ModelState.AddModelError("", $"Error updating match: {ex.Message}");
                }
                
                if (ModelState.ErrorCount == 0)
                {
                    return RedirectToAction(nameof(Index));
                }
            }
            
            var teams = await _activeTournamentService.GetAvailableTeamsAsync();
            var rounds = (await _roundService.GetAllRoundsAsync()).OrderBy(r => r.Sequence).ToList();
            
            ViewData["AwayTeamId"] = new SelectList(teams, "Id", "Name", match.AwayTeamId);
            ViewData["HomeTeamId"] = new SelectList(teams, "Id", "Name", match.HomeTeamId);
            ViewData["Rounds"] = new SelectList(rounds, "Id", "Name", match.RoundTemplateId);
            
            return View(match);
        }

        // GET: Admin/Matches/Delete/5
        public async Task<IActionResult> Delete(Guid? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }

            var match = await _matchService.GetMatchAsync(id.Value);
            if (match == null)
            {
                return NotFound();
            }

            return View(match);
        }

        // POST: Admin/Matches/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            await _matchService.DeleteMatchAsync(id);
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> GetGroups(Guid[] divisionIds)
        {
            var activeTournament = await _activeTournamentService.GetActiveTournamentAsync();
            if (activeTournament == null)
            {
                return NotFound("No active tournament found.");
            }
            var teams = await _activeTournamentService.GetTournamentTeamsAsync(Guid.Empty);
            _logger.LogInformation(divisionIds.Length + " div ids");
            if (divisionIds.Contains(Guid.Empty) == false && divisionIds.Length > 0)
            {
                teams = teams.Where(ttd => divisionIds.Contains(ttd.DivisionId));

            }
            var groups = teams.Select(ttd => new { id = ttd.GroupName, name = ttd.GroupName })
                .Distinct()
                .OrderBy(g => g.name)
                .ToList();
            return Json(groups);
        }

        private async Task<bool> MatchExists(Guid? id) => id.HasValue && await _matchService.GetMatchAsync(id.Value) != null;
    }

    public class MatchBatchEditItem
    {
        public Guid Id { get; set; }
        public int MatchNumber { get; set; }
        public DateTime ScheduledTime { get; set; }
        public string CourtLocation { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
    }
}

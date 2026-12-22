using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Net.NetworkInformation;
using VolleyballRallyManager.Lib.Data;
using VolleyballRallyManager.Lib.Models;

namespace VolleyballRallyManager.Lib.Services
{
    public class TournamentService : ITournamentService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<TournamentService> _logger;

        //TODO add logging to methods
        public TournamentService(ApplicationDbContext context, ILogger<TournamentService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task CreateTournamentAsync(Tournament tournament)
        {
            _context.Tournaments.Add(tournament);
            await _context.SaveChangesAsync();
            if (tournament.IsActive)
            {
                await _context.Tournaments
                    .Where(t => t.IsActive && t.Id != tournament.Id)
                    .ExecuteUpdateAsync(tournaments => tournaments.SetProperty(t => t.IsActive, false));
            }
        }

        public async Task SetActiveTournamentAsync(Guid tournamentId)
        {
            var tournaments = await _context.Tournaments.ToListAsync();
            foreach (var tournament in tournaments)
            {
                tournament.IsActive = false;
            }

            var activeTournament = await _context.Tournaments.FindAsync(tournamentId);
            if (activeTournament != null)
            {
                activeTournament.IsActive = true;
            }

            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<Division>> GetTournamentDivisionsAsync(Guid tournamentId)
        {
            return await _context.TournamentDivisions
                .Where(td => td.TournamentId == tournamentId)
                .Select(td => td.Division)
                .ToListAsync();
        }

        public async Task<IEnumerable<Team>> GetTournamentTeamsAsync(Guid tournamentId)
        {
            return await _context.TournamentTeamDivisions
                .Where(ttd => ttd.TournamentId == tournamentId)
                .Select(ttd => ttd.Team)
                .ToListAsync();
        }

        public async Task<int> GetTournamentTeamCountAsync(Guid tournamentId, Guid divisionId)
        {
            return await _context.TournamentTeamDivisions
                .CountAsync(ttd => ttd.TournamentId == tournamentId && ttd.DivisionId == divisionId);
        }

        public async Task<List<TournamentTeamDivision>> GetTournamentTeamAssignmentsAsync(Guid tournamentId, Guid? divisionId = null)
        {
            var query = _context.TournamentTeamDivisions
                .Include(ttd => ttd.Team)
                .Include(ttd => ttd.Division)
                .Where(ttd => ttd.TournamentId == tournamentId);
            if (divisionId.HasValue) query = query.Where(ttd => ttd.DivisionId == divisionId.Value);
            return await query.OrderBy(ttd => ttd.Division.Name).ThenBy(ttd => ttd.SeedNumber).ToListAsync();
        }

        public async Task<IEnumerable<Match>> GetTournamentMatchesAsync(Guid tournamentId)
        {
            return await _context.Matches
                .Where(m => m.TournamentId == tournamentId)
                .ToListAsync();
        }

        public async Task AddDivisionToTournamentAsync(Guid tournamentId, Guid divisionId)
        {
            if (_context.TournamentDivisions.Any(td => td.TournamentId == tournamentId && td.DivisionId == divisionId))
            {
                return;
            }
            var tournament = await _context.Tournaments.FindAsync(tournamentId);
            var division = await _context.Divisions.FindAsync(divisionId);

            if (tournament != null && division != null)
            {
                var tournamentDivision = new TournamentDivision
                {
                    TournamentId = tournamentId,
                    Tournament = tournament,
                    DivisionId = divisionId,
                    Division = division
                };
                _context.TournamentDivisions.Add(tournamentDivision);
                await _context.SaveChangesAsync();
            }
        }

        public async Task RemoveDivisionFromTournamentAsync(Guid tournamentId, Guid divisionId)
        {
            var tournamentDivision = await _context.TournamentDivisions
                .FirstOrDefaultAsync(td => td.TournamentId == tournamentId && td.DivisionId == divisionId);
            if (tournamentDivision != null)
            {
                _context.TournamentDivisions.Remove(tournamentDivision);
                await _context.SaveChangesAsync();
            }
        }

        public async Task AddTeamToTournamentAsync(Guid tournamentId, Guid teamId, Guid divisionId, string groupName, int seedNumber)
        {
            if (!_context.TournamentTeamDivisions.Any(ttd => ttd.TournamentId == tournamentId && ttd.TeamId == teamId && ttd.DivisionId == divisionId))
            {
                var division = await _context.Divisions.FindAsync(divisionId);
                if (division != null)
                {
                    _context.TournamentTeamDivisions.Add(new TournamentTeamDivision { TournamentId = tournamentId, TeamId = teamId, DivisionId = divisionId, Division = division, GroupName = groupName, SeedNumber = seedNumber });
                    await _context.SaveChangesAsync();
                }
            }
        }

        public async Task RemoveTeamFromTournamentAsync(Guid tournamentId, Guid teamId)
        {
            var tournamentTeamDivision = await _context.TournamentTeamDivisions
                .FirstOrDefaultAsync(ttd => ttd.TournamentId == tournamentId && ttd.TeamId == teamId);
            if (tournamentTeamDivision != null)
            {
                _context.TournamentTeamDivisions.Remove(tournamentTeamDivision);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<Tournament?> GetActiveTournamentAsync()
        {
            return await _context.Tournaments.FirstOrDefaultAsync(t => t.IsActive);
        }

        public async Task<Tournament?> GetTournamentByIdAsync(Guid tournamentId)
        {
            return await _context.Tournaments.FindAsync(tournamentId);
        }

        public async Task<IEnumerable<Tournament>> GetAllTournamentsAsync()
        {
            return await _context.Tournaments.ToListAsync();
        }

        public async Task UpdateTournamentAsync(Tournament tournament)
        {
            _context.Tournaments.Update(tournament);
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<Team>> GetTeamsByDivisionAsync(Division division, Guid? tournamentId = null)
        {
            var query = _context.TournamentTeamDivisions
                .Include(ttd => ttd.Team)
                .Where(ttd => ttd.DivisionId == division.Id);
            if (tournamentId.HasValue) query = query.Where(ttd => ttd.TournamentId == tournamentId.Value);
            return await query.Select(ttd => ttd.Team).Distinct().ToListAsync();
        }

        public async Task<IEnumerable<Team>> GetLeaderboardAsync(Guid divisionId)
        {
            var query = _context.TournamentTeamDivisions
            .Include(ttd => ttd.Team)
            .Where(ttd => ttd.DivisionId == divisionId)
            .OrderByDescending(ttd => ttd.TotalPoints)
            .ThenByDescending(ttd => ttd.ScoreDifference)
            .ThenByDescending(ttd => ttd.ScoreFor)
            .Select(ttd => ttd.Team);

            return await query.ToListAsync();
        }

        public async Task<List<TournamentTeamDivision>> GetDivisionLeaderboardAsync(Guid divisionId, Guid? tournamentId = null)
        {
            var query = _context.TournamentTeamDivisions
                .AsNoTracking()
                .Include(ttd => ttd.Team)
                .Where(ttd => ttd.DivisionId == divisionId);
            if (tournamentId.HasValue) query = query.Where(ttd => ttd.TournamentId == tournamentId.Value);
            return await query
                .OrderByDescending(ttd => ttd.TotalPoints)
                .ThenByDescending(ttd => ttd.ScoreDifference)
                .ThenByDescending(ttd => ttd.ScoreFor)
                .ThenBy(ttd => ttd.Team.Name)
                .ToListAsync();
        }

        public async Task RecalculateTeamStatisticsAsync(Guid teamId)
        {
            var tournamentTeamDivisions = await _context.TournamentTeamDivisions
                .Where(ttd => ttd.TeamId == teamId)
                .ToListAsync();

            foreach (var ttd in tournamentTeamDivisions)
            {
                // Reset statistics for each tournament-team-division
                ttd.MatchesPlayed = 0;
                ttd.Wins = 0;
                ttd.Draws = 0;
                ttd.Losses = 0;
                ttd.ScoreFor = 0;
                ttd.ScoreAgainst = 0;
                ttd.TotalPoints = 0;
                ttd.SetsFor = 0;
                ttd.SetsAgainst = 0;

                var nonPlayoffRoundIds = await _context.TournamentRounds
                    .Where(r => r.TournamentId == ttd.TournamentId && r.DivisionId == ttd.DivisionId && !r.IsPlayoff)
                    .Select(r => r.Id)
                    .ToListAsync();
                var matches = await _context.Matches
                    .Include(m => m.Sets)
                    .Where(m => (m.HomeTeamId == teamId || m.AwayTeamId == teamId) && m.IsFinished
                        && m.TournamentId == ttd.TournamentId && m.DivisionId == ttd.DivisionId
                        && nonPlayoffRoundIds.Contains(m.TournamentRoundId))
                    .ToListAsync();

                foreach (var match in matches)
                {
                    ttd.MatchesPlayed++;

                    if (match.HomeTeamId == teamId)
                    {
                        ttd.SetsFor += match.HomeTeamScore;
                        ttd.SetsAgainst += match.AwayTeamScore;
                        ttd.ScoreFor += match.Sets.Sum(s => s.HomeTeamScore);
                        ttd.ScoreAgainst += match.Sets.Sum(s => s.AwayTeamScore);

                        if (match.HomeTeamScore > match.AwayTeamScore)
                        {
                            ttd.Wins++;
                            ttd.TotalPoints += 3;
                        }
                        else if (match.HomeTeamScore < match.AwayTeamScore)
                        {
                            ttd.Losses++;
                        }
                        else
                        {
                            ttd.Draws++;
                            ttd.TotalPoints += 1;
                        }
                    }
                    else // Away team
                    {
                        ttd.SetsFor += match.AwayTeamScore;
                        ttd.SetsAgainst += match.HomeTeamScore;
                        ttd.ScoreFor += match.Sets.Sum(s => s.AwayTeamScore);
                        ttd.ScoreAgainst += match.Sets.Sum(s => s.HomeTeamScore);

                        if (match.AwayTeamScore > match.HomeTeamScore)
                        {
                            ttd.Wins++;
                            ttd.TotalPoints += 3;
                        }
                        else if (match.AwayTeamScore < match.HomeTeamScore)
                        {
                            ttd.Losses++;
                        }
                        else
                        {
                            ttd.Draws++;
                            ttd.TotalPoints += 1;
                        }
                    }
                }
            }
            await _context.SaveChangesAsync();
        }

        public Task GetDetailsAsync(Tournament tournament)
        {
            if (tournament == null)
            {
                return Task.CompletedTask;
            }
            tournament.TournamentDivisions = _context.TournamentDivisions.Where(td => td.TournamentId == tournament.Id).Include(td => td.Division).ToList();
            tournament.TournamentTeamDivisions = _context.TournamentTeamDivisions.Where(td => td.TournamentId == tournament.Id).Include(td => td.Division).Include(td => td.Team).ToList();
            return Task.CompletedTask;
        }

        public async Task<TournamentDetailsViewModel> GetTournamentDetailsAsync(Guid tournamentId)
        {
            var tournament = await GetTournamentByIdAsync(tournamentId);
            if (tournament == null)
            {
                throw new Exception("Tournament not found");
            }
            // Populate division statistics
            var divisionStats = await _context.TournamentTeamDivisions
                .Where(ttd => ttd.TournamentId == tournamentId)
                .Include(ttd => ttd.Division)
                .GroupBy(ttd => ttd.Division)
                .Select(g => new TournamentDivisionViewModel
                {
                    Division = g.Key,
                    DivisionId = g.Key.Id,
                    DivisionName = g.Key.Name,
                    GroupNames = g.Select(x => x.GroupName).Distinct().OrderBy(gn => gn).ToList(),
                    TeamCount = g.Count(),
                    RoundsCount = _context.TournamentRounds
                        .Count(m => m.TournamentId == tournamentId
                                 && m.DivisionId == g.Key.Id),
                    TotalMatches = _context.Matches
                        .Count(m => m.TournamentId == tournamentId
                                 && m.DivisionId == g.Key.Id),
                    CompletedMatches = _context.Matches
                        .Count(m => m.TournamentId == tournamentId
                                 && m.DivisionId == g.Key.Id
                                 && m.IsFinished)
                })
                .OrderBy(d => d.DivisionName)
                .ToListAsync();


            // Populate tournamentRound statistics grouped by division
            var roundStats = await _context.Matches
                .Where(m => m.TournamentId == tournamentId)
                .GroupBy(m => new { m.TournamentRoundId})
                .Select(g => new
                {
                    TournamentRoundId = g.Key.TournamentRoundId,
                    TeamIds = g.Select(m => m.HomeTeamId).Union(g.Select(m => m.AwayTeamId)).Distinct().ToList(),
                    TotalMatches = g.Count(),
                    CompletedMatches = g.Count(m => m.IsFinished)
                })
                .ToListAsync();

            var rounds = new List<TournamentRoundSummaryViewModel>();

            // Get all teams in tournament
            var teams = await _context.TournamentTeamDivisions
                .Where(ttd => ttd.TournamentId == tournamentId)
                .Include(ttd => ttd.Team)
                .Include(ttd => ttd.Division)
                .OrderBy(ttd => ttd.Division.Name)
                .ThenBy(ttd => ttd.GroupName)
                .ThenBy(ttd => ttd.Team.Name)
                .ToListAsync();

            // Get TournamentRounds
            var tournamentRounds = _context.TournamentRounds.Where(tr => tr.TournamentId == tournamentId).ToList();

            foreach (var tr in tournamentRounds)
            {
                var roundView = new TournamentRoundSummaryViewModel()
                {
                    TournamentRoundId = tr.Id,
                    TournamentId = tournament.Id,
                    DivisionId = tr.DivisionId,
                    IsFinished = tr.IsFinished,
                    IsLocked = tr.IsLocked,
                    RoundNumber = tr.RoundNumber,
                    AdvancingTeamsCount = tr.AdvancingTeamsCount,
                    AdvancingTeamSelectionStrategy = tr.AdvancingTeamSelectionStrategy,
                    MatchGenerationStrategy = tr.MatchGenerationStrategy,
                    TournamentName = tournament.Name,
                };
                var divisionStat = divisionStats.FirstOrDefault(rs => rs.DivisionId == roundView.DivisionId);
                if (divisionStat != null)
                {
                    roundView.DivisionName = divisionStat.DivisionName;
                }

                var round = await _context.RoundTemplates.FindAsync(tr.RoundTemplateId);
                if (round != null)
                {
                    roundView.RoundName = round.Name;
                    if (round.Sequence == 2)
                    {
                        roundView.RoundName = $"Round {roundView.RoundNumber}";
                    }
                }

                var roundStat = roundStats.FirstOrDefault(rs => rs.TournamentRoundId == roundView.TournamentRoundId);
                if (roundStat != null)
                {
                    roundView.TotalMatches = roundStat.TotalMatches;
                    roundView.CompletedMatches = roundStat.CompletedMatches;
                }
                roundView.TeamCount = await _context.TournamentRoundTeams.CountAsync(trt => trt.TournamentRoundId == tr.Id);
                roundView.HasMatchInProgress = await _context.Matches.AnyAsync(m => m.TournamentRoundId == tr.Id && m.ActualStartTime.HasValue && !m.IsFinished);
                
                await FixButtonState(roundView, tr);

                rounds.Add(roundView);
            }

            var viewModel = new TournamentDetailsViewModel
            {
                TournamentId = tournamentId,
                Tournament = tournament,
                Divisions = divisionStats,
                Rounds = rounds.OrderBy(r => r.DivisionName)
                        .ThenBy(r => r.RoundNumber).ToList(),
                Teams = teams,
                TeamsByDivision = teams.GroupBy(t => t.Division)
                    .ToDictionary(g => g.Key,
                                g => g.OrderBy(t => t.GroupName)
                                        .ThenBy(t => t.Team.Name).ToList())
            };

            return viewModel;
        }


        public async Task<TournamentRoundSummaryViewModel?> GetTournamentRoundSummaryAsync(Guid tournamentRoundId)
        {
            // Get the TournamentRound
            var tournamentRound = await _context.TournamentRounds.FindAsync(tournamentRoundId);
            if (tournamentRound == null)
            {
                return null;
            }

            // Get the tournament
            var tournament = await _context.Tournaments.FindAsync(tournamentRound.TournamentId);
            if (tournament == null)
            {
                return null;
            }

            // Get the tournamentRound name
            var round = await _context.RoundTemplates.FindAsync(tournamentRound.RoundTemplateId);

            // Get the division name
            var division = await _context.Divisions.FindAsync(tournamentRound.DivisionId);

            // Create the view model
            var roundView = new TournamentRoundSummaryViewModel
            {
                TournamentRoundId = tournamentRound.Id,
                TournamentId = tournament.Id,
                DivisionId = tournamentRound.DivisionId,
                IsFinished = tournamentRound.IsFinished,
                IsLocked = tournamentRound.IsLocked,
                RoundNumber = tournamentRound.RoundNumber,
                AdvancingTeamsCount = tournamentRound.AdvancingTeamsCount,
                AdvancingTeamSelectionStrategy = tournamentRound.AdvancingTeamSelectionStrategy,
                MatchGenerationStrategy = tournamentRound.MatchGenerationStrategy,
                TournamentName = tournament.Name,
                DivisionName = division?.Name ?? string.Empty,
                RoundName = round?.Name ?? string.Empty
            };

            // Get tournamentRound statistics (matches scheduled, matches played)
            var matchStats = await _context.Matches
                .Where(m => m.TournamentRoundId == tournamentRound.Id)
                .GroupBy(m => 1)
                .Select(g => new
                {
                    TotalMatches = g.Count(),
                    CompletedMatches = g.Count(m => m.IsFinished)
                })
                .FirstOrDefaultAsync();

            if (matchStats != null)
            {
                roundView.TotalMatches = matchStats.TotalMatches;
                roundView.CompletedMatches = matchStats.CompletedMatches;
            }

            // Get team count
            roundView.TeamCount = await _context.TournamentRoundTeams
                .CountAsync(trt => trt.TournamentRoundId == tournamentRound.Id);

            roundView.HasMatchInProgress = await _context.Matches.AnyAsync(m => m.TournamentRoundId == tournamentRound.Id && m.ActualStartTime.HasValue && !m.IsFinished);

            await FixButtonState(roundView, tournamentRound);

            return roundView;
        }

        public async Task<TournamentDivisionDetailsViewModel> GetTournamentDivisionDetailsAsync(Guid tournamentId, Guid divisionId)
        {
            // Get the tournament
            var tournament = await GetTournamentByIdAsync(tournamentId);
            if (tournament == null)
            {
                throw new Exception("Tournament not found");
            }

            // Get the division
            var division = await _context.Divisions.FindAsync(divisionId);
            if (division == null)
            {
                throw new Exception("Division not found");
            }

            // Get division statistics for this specific division
            var divisionStats = await _context.TournamentTeamDivisions
                .Where(ttd => ttd.TournamentId == tournamentId && ttd.DivisionId == divisionId)
                .Include(ttd => ttd.Division)
                .GroupBy(ttd => ttd.Division)
                .Select(g => new TournamentDivisionViewModel
                {
                    Division = g.Key,
                    DivisionId = g.Key.Id,
                    DivisionName = g.Key.Name,
                    GroupNames = g.Select(x => x.GroupName).Distinct().OrderBy(gn => gn).ToList(),
                    TeamCount = g.Count(),
                    RoundsCount = _context.TournamentRounds
                        .Count(m => m.TournamentId == tournamentId
                                 && m.DivisionId == g.Key.Id),
                    TotalMatches = _context.Matches
                        .Count(m => m.TournamentId == tournamentId
                                 && m.DivisionId == g.Key.Id),
                    CompletedMatches = _context.Matches
                        .Count(m => m.TournamentId == tournamentId
                                 && m.DivisionId == g.Key.Id
                                 && m.IsFinished)
                })
                .FirstOrDefaultAsync();

            // Create a default division stats if no teams are assigned yet
            if (divisionStats == null)
            {
                divisionStats = new TournamentDivisionViewModel
                {
                    Division = division,
                    DivisionId = division.Id,
                    DivisionName = division.Name,
                    GroupNames = new List<string>(),
                    TeamCount = 0,
                    RoundsCount = await _context.TournamentRounds
                        .CountAsync(m => m.TournamentId == tournamentId && m.DivisionId == divisionId),
                    TotalMatches = await _context.Matches
                        .CountAsync(m => m.TournamentId == tournamentId && m.DivisionId == divisionId),
                    CompletedMatches = await _context.Matches
                        .CountAsync(m => m.TournamentId == tournamentId && m.DivisionId == divisionId && m.IsFinished)
                };
            }

            // Get tournamentRound statistics for this specific division
            var roundStats = await _context.Matches
                .Where(m => m.TournamentId == tournamentId && m.DivisionId == divisionId)
                .GroupBy(m => new { m.TournamentRoundId })
                .Select(g => new
                {
                    TournamentRoundId = g.Key.TournamentRoundId,
                    TeamIds = g.Select(m => m.HomeTeamId).Union(g.Select(m => m.AwayTeamId)).Distinct().ToList(),
                    TotalMatches = g.Count(),
                    CompletedMatches = g.Count(m => m.IsFinished)
                })
                .ToListAsync();

            // Get all teams in this division
            var teams = await _context.TournamentTeamDivisions
                .Where(ttd => ttd.TournamentId == tournamentId && ttd.DivisionId == divisionId)
                .Include(ttd => ttd.Team)
                .Include(ttd => ttd.Division)
                .OrderBy(ttd => ttd.GroupName)
                .ThenBy(ttd => ttd.Team.Name)
                .ToListAsync();

            // Get TournamentRounds for this specific division
            var tournamentRounds = await _context.TournamentRounds
                .Where(tr => tr.TournamentId == tournamentId && tr.DivisionId == divisionId)
                .OrderBy(tr => tr.RoundNumber)
                .ToListAsync();

            var roundViewModels = new List<TournamentRoundSummaryViewModel>();

            foreach (var tr in tournamentRounds)
            {
                var roundView = new TournamentRoundSummaryViewModel()
                {
                    TournamentRoundId = tr.Id,
                    TournamentId = tournament!.Id,
                    DivisionId = tr.DivisionId,
                    IsFinished = tr.IsFinished,
                    IsLocked = tr.IsLocked,
                    IsPlayoff = tr.IsPlayoff,
                    RoundNumber = tr.RoundNumber,
                    AdvancingTeamsCount = tr.AdvancingTeamsCount,
                    AdvancingTeamSelectionStrategy = tr.AdvancingTeamSelectionStrategy,
                    MatchGenerationStrategy = tr.MatchGenerationStrategy,
                    TournamentName = tournament?.Name ?? "Unknown Tournament",
                    DivisionName = division?.Name ?? "Unknown Division",
                };

                var round = await _context.RoundTemplates.FindAsync(tr.RoundTemplateId);
                if (round != null)
                {
                    roundView.RoundName = round.Name;
                    if (round.Sequence == 2)
                    {
                        roundView.RoundName = $"Round {roundView.RoundNumber}";
                    }
                }

                var roundStat = roundStats.FirstOrDefault(rs => rs.TournamentRoundId == roundView.TournamentRoundId);
                if (roundStat != null)
                {
                    roundView.TotalMatches = roundStat.TotalMatches;
                    roundView.CompletedMatches = roundStat.CompletedMatches;
                }

                roundView.TeamCount = await _context.TournamentRoundTeams.CountAsync(trt => trt.TournamentRoundId == tr.Id);
                roundView.HasMatchInProgress = await _context.Matches.AnyAsync(m => m.TournamentRoundId == tr.Id && m.ActualStartTime.HasValue && !m.IsFinished);
              
                await FixButtonState(roundView, tr);

                roundViewModels.Add(roundView);
            }

            var viewModel = new TournamentDivisionDetailsViewModel
            {
                TournamentId = tournamentId,
                DivisionId = divisionId,
                Tournament = tournament!,
                Division = division!,
                DivisionStats = divisionStats,
                Rounds = roundViewModels,
                Teams = teams
            };
            return viewModel;
        }



        private async Task FixButtonState(ITournamentRoundButtonState roundView, TournamentRound tr)
        {
            var hasMatches = roundView.TotalMatches > 0;
            var allMatchesComplete = hasMatches && (roundView.CompletedMatches == roundView.TotalMatches);

            var hasTeams = roundView.TeamCount > 0;
            // Determine button visibility based on tournamentRound state
            roundView.CanFinalize = !tr.IsFinished && hasMatches && allMatchesComplete;
            
            // Generate Next RoundTemplate: Only if round is finished and NOT a playoff round
            roundView.CanGenerateNextRound = tr.IsFinished && !tr.IsPlayoff;
            
            roundView.CanSelectTeams = !hasTeams && tr.PreviousTournamentRoundId.HasValue;
            roundView.CanGenerateMatches = hasTeams && !tr.IsFinished && !tr.IsLocked;

            // Check if previous tournamentRound is finished for team selection
            if (roundView.CanSelectTeams && tr.PreviousTournamentRoundId.HasValue)
            {
                var previousRound = await _context.TournamentRounds.FindAsync(tr.PreviousTournamentRoundId.Value);
                roundView.CanSelectTeams = previousRound != null && previousRound.IsFinished;
            }
            // Allow manual team selection for flexibility in tournament management
            //roundView.CanSelectTeams = true;

            // Show Create Playoff RoundTemplate button when:
            // 1. RoundTemplate is finished (has rankings)
            // 2. RoundTemplate is NOT already a playoff round
            // 3. Has teams (rankings exist)
            roundView.ShowCreatePlayoffRound = tr.IsFinished && !tr.IsPlayoff && hasTeams;
        }

        public async Task<TournamentRoundDetailsViewModel?> GetTournamentRoundDetailsAsync(Guid tournamentRoundId)
        {
            // Get the TournamentRound
            var tournamentRound = await _context.TournamentRounds.FindAsync(tournamentRoundId);
            if (tournamentRound == null)
            {
                throw new Exception("Round not found");
            }


            var teams = await _context.TournamentRoundTeams
                .Include(trt => trt.Team)
                .Where(trt => trt.TournamentRoundId == tournamentRound.Id)
                .OrderBy(trt => trt.SeedNumber)
                .ToListAsync();

            var matches = await _context.Matches
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Include(m => m.Sets)
                .Where(m => m.TournamentRoundId == tournamentRound.Id)
                .OrderBy(m => m.MatchNumber)
                .ToListAsync();
            if (matches == null) {
                matches = new List<Match>();
            }
            if (tournamentRound.IsFinished)
            {
                // Order matches by winner's rank if round is finished
                matches = matches.OrderBy(m =>
                {
                    Guid winningTeamId;
                    if (m.HomeTeamScore > m.AwayTeamScore)
                    {
                        winningTeamId = m.HomeTeamId;
                    }
                    else if (m.AwayTeamScore > m.HomeTeamScore)
                    {
                        winningTeamId = m.AwayTeamId;
                    }
                    else
                    {
                        // In case of a draw, use a high value to push it to the end
                        return int.MaxValue;
                    }
                    var winningTeam = teams.FirstOrDefault(t => t.TeamId == winningTeamId);
                    return winningTeam != null ? winningTeam.Rank : int.MaxValue;
                }).ToList();
                teams = teams.OrderBy(t => t.Rank != 0 ? t.Rank : 999).ThenBy(t => t.SeedNumber).ToList();
            } else if (tournamentRound.RoundNumber == 1)
            {
                teams = teams.OrderBy(t => t.GroupName).OrderBy(t => t.Rank != 0 ? t.Rank : 999).ThenBy(t => t.SeedNumber).ToList();
            } else if (tournamentRound.GroupsInRound > 0)
            {
                teams = teams.OrderBy(t => t.GroupName).ThenBy(t => t.SeedNumber).ToList();
            } else
            {
                teams = teams.OrderBy(t => t.SeedNumber).ToList();
            }
            var teamViewModels = teams.Select(t => new TournamentRoundTeamSummaryViewModel
                {
                    TeamId = t.TeamId,
                    TeamName = t.Team?.Name ?? "Unknown",
                    SeedNumber = t.SeedNumber,
                    RankingPoints = t.RankingPoints,
                    Rank = t.Rank,
                    Points = t.Points,
                    MatchesPlayed = t.MatchesPlayed,
                    Wins = t.Wins,
                    Draws = t.Draws,
                    Losses = t.Losses,
                    SetsFor = t.SetsFor,
                    SetsAgainst = t.SetsAgainst,
                    SetsDifference = t.SetsDifference,
                    ScoreFor = t.ScoreFor,
                    ScoreAgainst = t.ScoreAgainst,
                    ScoreDifference = t.ScoreDifference,
                    GroupName = t.GroupName
                }).ToList();

            var hasMatches = matches.Any();
            var allMatchesComplete = matches.Any() && (matches.Count(m => m.IsFinished) == matches.Count());
            var tournament = await GetTournamentByIdAsync(tournamentRound.TournamentId);
            var viewModel = new TournamentRoundDetailsViewModel
            {
                Tournament = tournament,
                Division = await _context.Divisions.FindAsync(tournamentRound.DivisionId),
                CurrentRound = tournamentRound,
                Teams = teamViewModels,
                Matches = matches,
                TeamCount = teams.Count
            };
            if (tournamentRound.PreviousTournamentRoundId.HasValue)
            {
                var previousRound = await _context.TournamentRounds.FindAsync(tournamentRound.PreviousTournamentRoundId.Value);
                viewModel.PreviousRound = previousRound!;
            }
            if (tournamentRound.GroupingStrategy == GroupGenerationStrategy.GroupsInRound)
            {
                viewModel.GroupingStrategyLabel = $"{tournamentRound.GroupsInRound} Groups In Round";
            }
            else if (tournamentRound.GroupingStrategy == GroupGenerationStrategy.TeamsPerGroup)
            {
                viewModel.GroupingStrategyLabel = $"{tournamentRound.TeamsPerGroup} Teams Per Group";
            }
            else
            {
                viewModel.GroupingStrategyLabel = "Knockout";
            }
            viewModel.ShowTeamGroup = tournamentRound.GroupingStrategy != GroupGenerationStrategy.NoGroup;

            await FixButtonState(viewModel, tournamentRound);
            viewModel.CanSelectTeams = true;
            return viewModel;
        }
    }
}

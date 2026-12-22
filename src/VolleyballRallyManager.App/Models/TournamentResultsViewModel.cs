using VolleyballRallyManager.Lib.Models;

namespace VolleyballRallyManager.App.Models;

public sealed class TournamentResultsViewModel
{
    public Tournament? Tournament { get; init; }
    public List<TournamentAward> Awards { get; init; } = [];
    public TournamentRound? MostRecentRound { get; init; }
    public bool RecentRoundHasGroups { get; init; }
    public List<TournamentRoundTeam> RecentTopTeams { get; init; } = [];
    public List<(TournamentRound Round, TournamentRoundTeam? Winner)> EarlierRoundWinners { get; init; } = [];
}

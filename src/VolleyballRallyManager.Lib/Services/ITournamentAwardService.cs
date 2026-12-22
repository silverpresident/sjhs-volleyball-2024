using VolleyballRallyManager.Lib.Models;

namespace VolleyballRallyManager.Lib.Services;

public interface ITournamentAwardService
{
    Task<List<TournamentAward>> GetAllAsync();
    Task<List<TournamentAward>> GetPublishedForTournamentAsync(Guid tournamentId);
    Task<TournamentAward?> GetByIdAsync(Guid id);
    Task<TournamentAward> CreateAsync(TournamentAward award, string userName);
    Task<TournamentAward?> UpdateAsync(TournamentAward award, string userName);
    Task<bool> DeleteAsync(Guid id);
    Task<bool?> TogglePublishedAsync(Guid id, string userName);
    Task<int> SetTournamentPublishedAsync(Guid tournamentId, bool isPublished, string userName);
}

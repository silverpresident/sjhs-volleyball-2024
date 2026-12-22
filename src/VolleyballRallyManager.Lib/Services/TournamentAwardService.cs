using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VolleyballRallyManager.Lib.Data;
using VolleyballRallyManager.Lib.Models;

namespace VolleyballRallyManager.Lib.Services;

public sealed class TournamentAwardService(ApplicationDbContext context, ILogger<TournamentAwardService> logger) : ITournamentAwardService
{
    public async Task<List<TournamentAward>> GetAllAsync() => await context.TournamentAwards.AsNoTracking()
        .Include(a => a.Tournament).Include(a => a.Division).OrderBy(a => a.Tournament.Name).ThenBy(a => a.Label).ToListAsync();

    public async Task<List<TournamentAward>> GetPublishedForTournamentAsync(Guid tournamentId) => await context.TournamentAwards.AsNoTracking()
        .Include(a => a.Division).Where(a => a.TournamentId == tournamentId && a.IsPublished).OrderBy(a => a.Label).ToListAsync();

    public async Task<TournamentAward?> GetByIdAsync(Guid id) => await context.TournamentAwards.Include(a => a.Tournament).Include(a => a.Division).FirstOrDefaultAsync(a => a.Id == id);

    public async Task<TournamentAward> CreateAsync(TournamentAward award, string userName)
    {
        try { award.CreatedBy = award.UpdatedBy = userName; context.TournamentAwards.Add(award); await context.SaveChangesAsync(); return award; }
        catch (Exception ex) { logger.LogError(ex, "Could not create tournament award"); throw; }
    }

    public async Task<TournamentAward?> UpdateAsync(TournamentAward award, string userName)
    {
        try
        {
            var current = await context.TournamentAwards.FirstOrDefaultAsync(a => a.Id == award.Id);
            if (current == null) return null;
            current.Label = award.Label; current.Recipient = award.Recipient; current.PublicNote = award.PublicNote;
            current.TournamentId = award.TournamentId; current.DivisionId = award.DivisionId;
            current.IsPublished = award.IsPublished; current.InternalNote = award.InternalNote;
            current.UpdatedBy = userName; current.UpdatedAt = DateTime.Now;
            await context.SaveChangesAsync(); return current;
        }
        catch (Exception ex) { logger.LogError(ex, "Could not update tournament award {AwardId}", award.Id); throw; }
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var award = await context.TournamentAwards.FindAsync(id); if (award == null) return false;
        context.TournamentAwards.Remove(award); await context.SaveChangesAsync(); return true;
    }

    public async Task<bool?> TogglePublishedAsync(Guid id, string userName)
    {
        var award = await context.TournamentAwards.FindAsync(id); if (award == null) return null;
        award.IsPublished = !award.IsPublished; award.UpdatedBy = userName; award.UpdatedAt = DateTime.Now;
        await context.SaveChangesAsync(); return award.IsPublished;
    }

    public async Task<int> SetTournamentPublishedAsync(Guid tournamentId, bool isPublished, string userName)
    {
        try
        {
            return await context.TournamentAwards
                .Where(a => a.TournamentId == tournamentId && a.IsPublished != isPublished)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(a => a.IsPublished, isPublished)
                    .SetProperty(a => a.UpdatedBy, userName)
                    .SetProperty(a => a.UpdatedAt, DateTime.Now));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not set published state for tournament {TournamentId} awards", tournamentId);
            throw;
        }
    }
}

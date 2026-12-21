using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VolleyballRallyManager.Lib.Data;
using VolleyballRallyManager.Lib.Models;

namespace VolleyballRallyManager.Lib.Services;

/// <summary>Database-backed division operations.</summary>
public sealed class DivisionService(ApplicationDbContext context, ILogger<DivisionService> logger) : IDivisionService
{
    public async Task<IReadOnlyList<Division>> GetAllAsync() => await context.Divisions.AsNoTracking().OrderBy(d => d.Name).ToListAsync();

    public async Task<Division?> GetByIdAsync(Guid id) => await context.Divisions.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);

    public async Task<Division> CreateAsync(string name, string colorHex, string userId)
    {
        var division = new Division { Name = name.Trim(), ColorHex = colorHex.Trim(), CreatedBy = userId, UpdatedBy = userId };
        context.Divisions.Add(division);
        await context.SaveChangesAsync();
        logger.LogInformation("Created division {DivisionId} by {UserId}", division.Id, userId);
        return division;
    }

    public async Task<Division?> UpdateAsync(Guid id, string name, string colorHex, string userId)
    {
        var division = await context.Divisions.FirstOrDefaultAsync(d => d.Id == id);
        if (division == null) return null;
        division.Name = name.Trim(); division.ColorHex = colorHex.Trim(); division.UpdatedBy = userId; division.UpdatedAt = DateTime.Now;
        await context.SaveChangesAsync();
        return division;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var division = await context.Divisions.FirstOrDefaultAsync(d => d.Id == id);
        if (division == null) return false;
        var inUse = await context.TournamentDivisions.AnyAsync(x => x.DivisionId == id)
            || await context.TournamentTeamDivisions.AnyAsync(x => x.DivisionId == id)
            || await context.TournamentRounds.AnyAsync(x => x.DivisionId == id);
        if (inUse)
        {
            logger.LogWarning("Division {DivisionId} was not deleted because it is in use", id);
            return false;
        }
        context.Divisions.Remove(division);
        await context.SaveChangesAsync();
        return true;
    }
}

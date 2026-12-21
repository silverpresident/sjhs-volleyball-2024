using VolleyballRallyManager.Lib.Models;

namespace VolleyballRallyManager.Lib.Services;

/// <summary>Manages tournament divisions.</summary>
public interface IDivisionService
{
    /// <summary>Lists divisions.</summary>
    Task<IReadOnlyList<Division>> GetAllAsync();
    /// <summary>Finds a division by identifier.</summary>
    Task<Division?> GetByIdAsync(Guid id);
    /// <summary>Creates a division.</summary>
    Task<Division> CreateAsync(string name, string colorHex, string userId);
    /// <summary>Updates a division.</summary>
    Task<Division?> UpdateAsync(Guid id, string name, string colorHex, string userId);
    /// <summary>Deletes an unused division; returns false if missing or referenced.</summary>
    Task<bool> DeleteAsync(Guid id);
}

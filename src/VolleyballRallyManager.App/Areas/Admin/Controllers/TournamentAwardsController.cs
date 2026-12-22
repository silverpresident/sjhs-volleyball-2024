using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VolleyballRallyManager.Lib.Data;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.App.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Administrator")]
public sealed class TournamentAwardsController(ITournamentAwardService service, ApplicationDbContext db, IActiveTournamentService activeTournamentService, ILogger<TournamentAwardsController> logger) : Controller
{
    public async Task<IActionResult> Index() => View(await service.GetAllAsync());

    public async Task<IActionResult> Create()
    {
        var activeTournament = await activeTournamentService.GetActiveTournamentAsync();
        var award = new TournamentAward { TournamentId = activeTournament?.Id ?? Guid.Empty };
        await PopulateSelections(award.TournamentId);
        return View(award);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TournamentAward award)
    {
        if (!await ValidReferences(award)) return BadRequest("Invalid tournament or division.");
        if (!ModelState.IsValid) { await PopulateSelections(award.TournamentId); return View(award); }
        await service.CreateAsync(award, User.Identity?.Name ?? "admin"); return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var award = await service.GetByIdAsync(id); if (award == null) return NotFound();
        await PopulateSelections(award.TournamentId); return View(award);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, TournamentAward award)
    {
        if (id != award.Id) return NotFound();
        var existing = await service.GetByIdAsync(id);
        if (existing == null) return NotFound();
        award.TournamentId = existing.TournamentId;
        if (!await ValidReferences(award)) return BadRequest("Invalid tournament or division.");
        if (!ModelState.IsValid) { await PopulateSelections(award.TournamentId); return View(award); }
        if (await service.UpdateAsync(award, User.Identity?.Name ?? "admin") == null) return NotFound();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(Guid id)
    {
        var award = await service.GetByIdAsync(id); return award == null ? NotFound() : View(award);
    }
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id)
    {
        if (!await service.DeleteAsync(id)) return NotFound(); return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePublished(Guid id)
    {
        try
        {
            var status = await service.TogglePublishedAsync(id, User.Identity?.Name ?? "admin");
            if (status == null) return NotFound();
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex) { logger.LogError(ex, "Could not toggle award publication {AwardId}", id); return StatusCode(500); }
    }

    private async Task PopulateSelections(Guid? selectedTournamentId = null)
    {
        ViewBag.Tournaments = new SelectList(await db.Tournaments.AsNoTracking().OrderBy(t => t.Name).ToListAsync(), "Id", "Name", selectedTournamentId);
        ViewBag.Divisions = new SelectList(await db.Divisions.AsNoTracking().OrderBy(d => d.Name).ToListAsync(), "Id", "Name");
    }

    private async Task<bool> ValidReferences(TournamentAward award) => await db.Tournaments.AnyAsync(t => t.Id == award.TournamentId)
        && (!award.DivisionId.HasValue || await db.Divisions.AnyAsync(d => d.Id == award.DivisionId.Value));
}

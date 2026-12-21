using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.App.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class DivisionsController : Controller
    {
        private readonly IDivisionService _divisionService;
        private readonly ILogger<DivisionsController> _logger;

        public DivisionsController(IDivisionService divisionService, ILogger<DivisionsController> logger)
        {
            _divisionService = divisionService;
            _logger = logger;
        }

        // GET: Admin/Divisions
        public async Task<IActionResult> Index()
        {
            return View(await _divisionService.GetAllAsync());
        }

        // GET: Admin/Divisions/Details/5
        public async Task<IActionResult> Details(Guid? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var division = await _divisionService.GetByIdAsync(id.Value);
            if (division == null)
            {
                return NotFound();
            }

            return View(division);
        }

        // GET: Admin/Divisions/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Admin/Divisions/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,ColorHex")] Division division)
        {
            if (ModelState.IsValid)
            {
                await _divisionService.CreateAsync(division.Name, division.ColorHex, User.Identity?.Name ?? "system");
                return RedirectToAction(nameof(Index));
            }
            return View(division);
        }

        // GET: Admin/Divisions/Edit/5
        public async Task<IActionResult> Edit(Guid? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var division = await _divisionService.GetByIdAsync(id.Value);
            if (division == null)
            {
                return NotFound();
            }
            return View(division);
        }

        // POST: Admin/Divisions/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, [Bind("Id,Name,ColorHex")] Division model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var division = await _divisionService.GetByIdAsync(id);
                    if (division == null)
                    {
                        return NotFound();
                    }
                    await _divisionService.UpdateAsync(id, model.Name, model.ColorHex, User.Identity?.Name ?? "system");
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await DivisionExists(model.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        // GET: Admin/Divisions/Delete/5
        public async Task<IActionResult> Delete(Guid? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var division = await _divisionService.GetByIdAsync(id.Value);
            if (division == null)
            {
                return NotFound();
            }

            return View(division);
        }

        // POST: Admin/Divisions/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            try
            {
                var deleted = await _divisionService.DeleteAsync(id);
                if (!deleted)
                {
                    TempData["Error"] = "Cannot delete division. It may be missing or used in tournaments, teams, or rounds.";
                    return RedirectToAction(nameof(Index));
                }
               TempData["Success"] = "Division deleted successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting division {DivisionId}", id);
                TempData["Error"] = "An error occurred while deleting the division.";
                return RedirectToAction(nameof(Index));
            }
        }

        private async Task<bool> DivisionExists(Guid id) => await _divisionService.GetByIdAsync(id) != null;
    }
}

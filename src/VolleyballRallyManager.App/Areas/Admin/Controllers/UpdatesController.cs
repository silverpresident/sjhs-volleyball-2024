using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.App.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    public class UpdatesController : Controller
    {
        private readonly IMatchService _matchService;
        private readonly ILogger<UpdatesController> _logger;

        public UpdatesController(IMatchService matchService, ILogger<UpdatesController> logger)
        {
            _matchService = matchService;
            _logger = logger;
        }

        // GET: Admin/Updates
        public async Task<IActionResult> Index()
        {
            try
            {
                var updates = await _matchService.GetRecentUpdatesAsync();
                
                return View(updates);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading match updates");
                TempData["ErrorMessage"] = "Error loading match updates.";
                return View(new List<MatchUpdate>());
            }
        }

        // GET: Admin/Updates/Details/5
        public async Task<IActionResult> Details(Guid? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var matchUpdate = await _matchService.GetMatchUpdateAsync(id.Value);
            if (matchUpdate == null)
            {
                return NotFound();
            }

            return View(matchUpdate);
        }
        

        // GET: Admin/Updates/Edit/5
        public async Task<IActionResult> Edit(Guid? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var matchUpdate = await _matchService.GetMatchUpdateAsync(id.Value);
            if (matchUpdate == null)
            {
                return NotFound();
            }
            return View(matchUpdate);
        }

        // POST: Admin/Updates/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, [Bind("Id,Title,Content,UpdateType,CreatedDate")] MatchUpdate matchUpdate)
        {
            if (id != matchUpdate.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var updated = await _matchService.UpdateMatchUpdateAsync(matchUpdate);
                    if (updated == null) return NotFound();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (await _matchService.GetMatchUpdateAsync(matchUpdate.Id) == null)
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
            return View(matchUpdate);
        }

        // GET: Admin/Updates/Delete/5
        public async Task<IActionResult> Delete(Guid? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var matchUpdate = await _matchService.GetMatchUpdateAsync(id.Value);
            if (matchUpdate == null)
            {
                return NotFound();
            }

            return View(matchUpdate);
        }

        // POST: Admin/Updates/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            await _matchService.DeleteMatchUpdateAsync(id);
            return RedirectToAction(nameof(Index));
        }

    }
}

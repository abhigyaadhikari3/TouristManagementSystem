using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TourismManagementSystem.Data;
using TourismManagementSystem.Models;
using Microsoft.AspNetCore.Authorization; // For [Authorize]
using Microsoft.AspNetCore.Identity;     // For UserManager
using TourismManagementSystem.Constants; // For Roles

namespace TourismManagementSystem.Controllers
{
    // Restrict access to this controller to Travel Agents only
    [Authorize(Roles = Roles.TravelAgent)]
    public class TourDateController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager; // Injected UserManager

        public TourDateController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: TourDate?tourId=X (Lists tour dates for a specific tour owned by the agent)
        public async Task<IActionResult> Index(int? tourId)
        {
            if (tourId == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid("You must have a Travel Agent Profile.");

            var tour = await _context.Tours
                                     .Include(t => t.TravelAgentProfile)
                                     .FirstOrDefaultAsync(t => t.Id == tourId && t.TravelAgentProfileId == travelAgentProfile.Id);

            if (tour == null) return NotFound("Tour not found or you do not own this tour.");

            ViewData["TourId"] = tour.Id;
            ViewData["TourTitle"] = tour.Title;

            var tourDates = await _context.TourDates
                                          .Where(td => td.TourId == tourId)
                                          .Include(td => td.Tour) // Include Tour for display
                                          .OrderBy(td => td.Date) // Order chronologically
                                          .ToListAsync();

            return View(tourDates);
        }

        // GET: TourDate/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            var tourDate = await _context.TourDates
                .Include(t => t.Tour) // Include the Tour
                    .ThenInclude(t => t.TravelAgentProfile) // Then include the TravelAgentProfile from the Tour
                        .ThenInclude(tp => tp.ApplicationUser) // And then the ApplicationUser from the TravelAgentProfile
                .FirstOrDefaultAsync(m => m.Id == id);

            if (tourDate == null || tourDate.Tour.TravelAgentProfileId != travelAgentProfile.Id)
            {
                return NotFound("Tour Date not found or you do not own its associated tour.");
            }

            ViewData["TourId"] = tourDate.TourId; // Set TourId for "Back to List" link
            return View(tourDate);
        }

        // GET: TourDate/Create?tourId=X (Creates a new tour date for a specific tour)
        public async Task<IActionResult> Create(int? tourId)
        {
            if (tourId == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            var tour = await _context.Tours
                                     .FirstOrDefaultAsync(t => t.Id == tourId && t.TravelAgentProfileId == travelAgentProfile.Id);

            if (tour == null) return NotFound("Tour not found or you do not own this tour.");

            ViewData["TourId"] = tour.Id;
            ViewData["TourTitle"] = tour.Title;
            ViewData["MaxGroupSize"] = tour.MaxGroupSize; // Pass max group size for initial capacity

            // Pre-fill with tourId and default values
            var newTourDate = new TourDate
            {
                TourId = tour.Id,
                Date = DateTime.Today.AddDays(7), // Default to one week from now
                Capacity = tour.MaxGroupSize, // Default capacity to tour's max group size
                IsAvailable = true
            };

            return View(newTourDate);
        }

        // POST: TourDate/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Date,Capacity,IsAvailable,TourId")] TourDate tourDate)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            var tour = await _context.Tours
                                     .FirstOrDefaultAsync(t => t.Id == tourDate.TourId && t.TravelAgentProfileId == travelAgentProfile.Id);

            if (tour == null) return NotFound("Tour not found or you do not own this tour.");

            // Ensure capacity doesn't exceed tour's max group size
            if (tourDate.Capacity > tour.MaxGroupSize)
            {
                ModelState.AddModelError(nameof(tourDate.Capacity), $"Capacity cannot exceed the tour's maximum group size of {tour.MaxGroupSize}.");
            }

            ModelState.Remove(nameof(tourDate.Tour)); // Remove navigation property from validation

            if (ModelState.IsValid)
            {
                _context.Add(tourDate);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Tour date '{tourDate.Date.ToShortDateString()}' created successfully for {tour.Title}.";
                return RedirectToAction(nameof(Index), new { tourId = tourDate.TourId });
            }

            // Repopulate ViewData if returning with errors
            ViewData["TourId"] = tour.Id;
            ViewData["TourTitle"] = tour.Title;
            ViewData["MaxGroupSize"] = tour.MaxGroupSize;
            return View(tourDate);
        }

        // GET: TourDate/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            var tourDate = await _context.TourDates
                                         .Include(td => td.Tour)
                                         .FirstOrDefaultAsync(td => td.Id == id);

            if (tourDate == null || tourDate.Tour.TravelAgentProfileId != travelAgentProfile.Id)
            {
                return NotFound("Tour Date not found or you do not own its associated tour.");
            }

            ViewData["TourId"] = tourDate.TourId;
            ViewData["TourTitle"] = tourDate.Tour.Title;
            ViewData["MaxGroupSize"] = tourDate.Tour.MaxGroupSize; // Pass max group size for validation
            return View(tourDate);
        }

        // POST: TourDate/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Date,Capacity,IsAvailable,TourId")] TourDate tourDate)
        {
            if (id != tourDate.Id) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles.AsNoTracking()
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            var tour = await _context.Tours.AsNoTracking()
                                     .FirstOrDefaultAsync(t => t.Id == tourDate.TourId);

            if (tour == null || tour.TravelAgentProfileId != travelAgentProfile.Id)
            {
                return NotFound("Tour not found or you do not own this tour.");
            }

            // Ensure capacity doesn't exceed tour's max group size
            if (tourDate.Capacity > tour.MaxGroupSize)
            {
                ModelState.AddModelError(nameof(tourDate.Capacity), $"Capacity cannot exceed the tour's maximum group size of {tour.MaxGroupSize}.");
            }

            ModelState.Remove(nameof(tourDate.Tour)); // Remove navigation property from validation

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(tourDate);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TourDateExists(tourDate.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                TempData["SuccessMessage"] = $"Tour date '{tourDate.Date.ToShortDateString()}' updated successfully for {tour.Title}.";
                return RedirectToAction(nameof(Index), new { tourId = tourDate.TourId });
            }
            // Repopulate ViewData if returning with errors
            ViewData["TourId"] = tour.Id;
            ViewData["TourTitle"] = tour.Title;
            ViewData["MaxGroupSize"] = tour.MaxGroupSize;
            return View(tourDate);
        }

        // GET: TourDate/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            var tourDate = await _context.TourDates
                .Include(t => t.Tour) // Include the Tour
                    .ThenInclude(t => t.TravelAgentProfile) // Then include the TravelAgentProfile from the Tour
                        .ThenInclude(tp => tp.ApplicationUser) // And then the ApplicationUser from the TravelAgentProfile
                .FirstOrDefaultAsync(m => m.Id == id);

            if (tourDate == null || tourDate.Tour.TravelAgentProfileId != travelAgentProfile.Id)
            {
                return NotFound("Tour Date not found or you do not own its associated tour.");
            }

            ViewData["TourId"] = tourDate.TourId; // Set TourId for "Back to List" link
            return View(tourDate);
        }

        // POST: TourDate/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            var tourDate = await _context.TourDates
                                         .Include(td => td.Tour) // Include Tour to verify ownership
                                         .FirstOrDefaultAsync(td => td.Id == id);

            if (tourDate == null || tourDate.Tour.TravelAgentProfileId != travelAgentProfile.Id)
            {
                return NotFound("Tour Date not found or you do not own its associated tour.");
            }

            _context.TourDates.Remove(tourDate);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Tour date '{tourDate.Date.ToShortDateString()}' deleted successfully.";
            return RedirectToAction(nameof(Index), new { tourId = tourDate.TourId });
        }

        private bool TourDateExists(int id)
        {
            return _context.TourDates.Any(e => e.Id == id);
        }
    }
}
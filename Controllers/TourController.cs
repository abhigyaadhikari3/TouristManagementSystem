using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TourismManagementSystem.Data;
using TourismManagementSystem.Models;
using Microsoft.AspNetCore.Authorization; // For [Authorize] and [Authorize(Roles = "...")]
using Microsoft.AspNetCore.Identity;     // For UserManager to get current user ID
using TourismManagementSystem.Constants; // For Roles constants

namespace TourismManagementSystem.Controllers
{
    // Restrict access to this entire controller to users with the "TravelAgent" role
    [Authorize(Roles = Roles.TravelAgent)]
    public class TourController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager; // Injected UserManager

        public TourController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Tour (Displays tours created by the logged-in Travel Agent)
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User); // Get current logged-in user's ID
            if (userId == null) return Unauthorized();

            // Find the TravelAgentProfile associated with the current user
            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);

            if (travelAgentProfile == null)
            {
                // If no profile, redirect them to create one first
                TempData["ErrorMessage"] = "You must create a Travel Agent Profile before managing tours.";
                return RedirectToAction("Index", "TravelAgentProfile");
            }

            // Get all tours associated with this Travel Agent Profile
            var myTours = _context.Tours
                                  .Include(t => t.TravelAgentProfile)
                                   .Include(t => t.TourDates)
                                  .Where(t => t.TravelAgentProfileId == travelAgentProfile.Id);

            return View(await myTours.ToListAsync());
        }

        // GET: Tour/Details/5
        // Ensures an agent can only view details of their own tours.
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid(); // Agent profile not found

            var tour = await _context.Tours
                .Include(t => t.TravelAgentProfile)
                .FirstOrDefaultAsync(m => m.Id == id && m.TravelAgentProfileId == travelAgentProfile.Id); // Check ownership

            if (tour == null) return NotFound();

            return View(tour);
        }

        // GET: Tour/Create
        // Prepares the form for creating a new tour.
        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            // Ensure the agent has a profile before creating a tour
            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null)
            {
                TempData["ErrorMessage"] = "You must create a Travel Agent Profile before creating tours.";
                return RedirectToAction("Create", "TravelAgentProfile");
            }

            // No need for a dropdown to select TravelAgentProfileId, as it's automatically set.
            return View();
        }

        // POST: Tour/Create
        // Creates a new tour and automatically links it to the current Travel Agent's profile.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Title,Description,Destination,Duration,Price,MaxGroupSize,ImageUrl")] Tour tour)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null)
            {
                ModelState.AddModelError(string.Empty, "Travel Agent Profile not found. Please create one.");
                return View(tour);
            }

            tour.TravelAgentProfileId = travelAgentProfile.Id; // CRUCIAL: Link tour to current agent's profile

            // Remove navigation property from ModelState validation as it's handled internally
            ModelState.Remove(nameof(tour.TravelAgentProfile));
            ModelState.Remove(nameof(tour.TravelAgentProfileId)); // Sometimes needed explicitly if not in bind

            if (ModelState.IsValid)
            {
                _context.Add(tour);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(tour);
        }

        // GET: Tour/Edit/5
        // Ensures an agent can only edit their own tours.
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            var tour = await _context.Tours.FindAsync(id);
            if (tour == null || tour.TravelAgentProfileId != travelAgentProfile.Id) // Check ownership
            {
                return NotFound(); // Tour not found or doesn't belong to current agent
            }

            return View(tour);
        }

        // POST: Tour/Edit/5
        // Updates a tour, maintaining its link to the Travel Agent.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Description,Destination,Duration,Price,MaxGroupSize,ImageUrl")] Tour tour)
        {
            if (id != tour.Id) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles.AsNoTracking()
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            // Fetch the existing tour to ensure the TravelAgentProfileId is not tampered by client.
            var existingTour = await _context.Tours.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
            if (existingTour == null || existingTour.TravelAgentProfileId != travelAgentProfile.Id)
            {
                return Forbid(); // Attempt to edit someone else's tour or non-existent tour
            }

            // Restore the TravelAgentProfileId from the existing tour or from the current agent's profile.
            tour.TravelAgentProfileId = travelAgentProfile.Id;

            // Remove navigation property from ModelState validation as it's handled internally
            ModelState.Remove(nameof(tour.TravelAgentProfile));
            ModelState.Remove(nameof(tour.TravelAgentProfileId));

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(tour);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TourExists(tour.Id))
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
            return View(tour);
        }

        // GET: Tour/Delete/5
        // Ensures an agent can only access the delete confirmation page for their own tours.
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            var tour = await _context.Tours
                .Include(t => t.TravelAgentProfile)
                .FirstOrDefaultAsync(m => m.Id == id && m.TravelAgentProfileId == travelAgentProfile.Id); // Check ownership
            if (tour == null) return NotFound();

            return View(tour);
        }

        // POST: Tour/Delete/5
        // Deletes a tour if it belongs to the current Travel Agent.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            var tour = await _context.Tours.FindAsync(id);
            if (tour == null || tour.TravelAgentProfileId != travelAgentProfile.Id) // Check ownership
            {
                return NotFound(); // Tour not found or doesn't belong to current agent
            }

            _context.Tours.Remove(tour);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool TourExists(int id)
        {
            return _context.Tours.Any(e => e.Id == id);
        }
    }
}
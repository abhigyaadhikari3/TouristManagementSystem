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
using TourismManagementSystem.Constants; // For Roles.TravelAgent

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;


namespace TourismManagementSystem.Controllers
{
    // Restrict access to this entire controller to users with the "TravelAgent" role
    [Authorize(Roles = Roles.TravelAgent)]
    public class TravelAgentProfileController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager; // Injected UserManager

        public TravelAgentProfileController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager; // Initialized UserManager
        }

        // GET: TravelAgentProfile
        // This action now ensures a Travel Agent either sees their profile or is prompted to create one.
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User); // Get the ID of the current logged-in user
            if (userId == null)
            {
                // This scenario should be rare due to [Authorize], but as a fallback
                return RedirectToPage("/Account/Login", new { area = "Identity" });
            }

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                  .Include(t => t.ApplicationUser)
                                                  .FirstOrDefaultAsync(m => m.ApplicationUserId == userId);

            if (travelAgentProfile == null)
            {
                // If the Travel Agent doesn't have a profile yet, redirect them to the Create action
                return RedirectToAction(nameof(Create));
            }

            // Return a list containing only the current user's profile to match IEnumerable expectation of scaffolded view
            return View(new List<TravelAgentProfile> { travelAgentProfile });
        }

        // GET: TravelAgentProfile/Details/5
        // Ensures a Travel Agent can only view details of their own profile.
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User); // Get current user ID
            if (userId == null) return Unauthorized(); // Should not happen with [Authorize]

            var travelAgentProfile = await _context.TravelAgentProfiles
                .Include(t => t.ApplicationUser)
                .FirstOrDefaultAsync(m => m.Id == id && m.ApplicationUserId == userId); // Check ownership

            if (travelAgentProfile == null)
            {
                return NotFound(); // Profile not found or doesn't belong to current user
            }

            return View(travelAgentProfile);
        }

        // GET: TravelAgentProfile/Create
        // Prevents a Travel Agent from creating multiple profiles.
        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            // Check if the user already has a profile
            var existingProfile = await _context.TravelAgentProfiles
                                                .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (existingProfile != null)
            {
                // If they already have a profile, redirect to edit it
                return RedirectToAction(nameof(Edit), new { id = existingProfile.Id });
            }

            // If no profile exists, proceed to create one.
            // Removed: ViewData["ApplicationUserId"] = new SelectList(_context.Users, "Id", "Id");
            return View();
        }

        // POST: TravelAgentProfile/Create
        // Creates a new profile and automatically links it to the current Travel Agent.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,AgencyName,Bio,YearsOfExperience,ContactPerson,ABN,ProfileImageUrl")] TravelAgentProfile travelAgentProfile)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            // Re-check to prevent multiple profiles in case of race conditions or direct POST
            var existingProfile = await _context.TravelAgentProfiles
                                                .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (existingProfile != null)
            {
                ModelState.AddModelError(string.Empty, "You already have a travel agent profile. Please edit your existing one.");
                // Option: Redirect to edit instead of showing error on form
                // return RedirectToAction(nameof(Edit), new { id = existingProfile.Id });
                return View(travelAgentProfile);
            }

            travelAgentProfile.ApplicationUserId = userId; // CRUCIAL: Link profile to current user's ID

            // Remove ApplicationUser and ApplicationUserId from ModelState validation
            // because they are set internally and not by user input.
            ModelState.Remove(nameof(travelAgentProfile.ApplicationUser)); // Use nameof for type safety
            ModelState.Remove(nameof(travelAgentProfile.ApplicationUserId));

            if (ModelState.IsValid)
            {
                _context.Add(travelAgentProfile);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index)); // Redirect to Index to show the created profile
            }

            // If model state is not valid, re-display the form
            return View(travelAgentProfile);
        }

        // GET: TravelAgentProfile/Edit/5
        // Ensures a Travel Agent can only edit their own profile.
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles.FindAsync(id);

            // Check if profile exists AND if it belongs to the current user
            if (travelAgentProfile == null || travelAgentProfile.ApplicationUserId != userId)
            {
                return NotFound(); // Or return Forbid() if they tried to access someone else's profile
            }
            // Removed: ViewData["ApplicationUserId"] = new SelectList(_context.Users, "Id", "Id", travelAgentProfile.ApplicationUserId);
            return View(travelAgentProfile);
        }

        // POST: TravelAgentProfile/Edit/5
        // Updates the profile, maintaining the link to the current Travel Agent.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,AgencyName,Bio,YearsOfExperience,ContactPerson,ABN,ProfileImageUrl")] TravelAgentProfile travelAgentProfile)
        {
            if (id != travelAgentProfile.Id)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            // Fetch the existing profile to ensure the ApplicationUserId is not tampered by client.
            var existingProfile = await _context.TravelAgentProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
            if (existingProfile == null) return NotFound();

            // Ensure the profile being edited still belongs to the current user
            if (existingProfile.ApplicationUserId != userId)
            {
                return Forbid(); // Attempt to edit someone else's profile
            }

            travelAgentProfile.ApplicationUserId = userId; // Re-assign to ensure the FK remains correct

            // Remove ApplicationUser and ApplicationUserId from ModelState validation.
            ModelState.Remove(nameof(travelAgentProfile.ApplicationUser));
            ModelState.Remove(nameof(travelAgentProfile.ApplicationUserId));

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(travelAgentProfile);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TravelAgentProfileExists(travelAgentProfile.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index)); // Redirect to Index after successful edit
            }
            // Removed: ViewData["ApplicationUserId"] = new SelectList(_context.Users, "Id", "Id", travelAgentProfile.ApplicationUserId);
            return View(travelAgentProfile);
        }

        // GET: TravelAgentProfile/Delete/5
        // Ensures a Travel Agent can only delete their own profile.
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                .Include(t => t.ApplicationUser)
                .FirstOrDefaultAsync(m => m.Id == id && m.ApplicationUserId == userId); // Check ownership
            if (travelAgentProfile == null)
            {
                return NotFound();
            }

            return View(travelAgentProfile);
        }

        // POST: TravelAgentProfile/Delete/5
        // Deletes the profile if it belongs to the current Travel Agent.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles.FindAsync(id);

            // Check if profile exists AND if it belongs to the current user before deleting
            if (travelAgentProfile == null || travelAgentProfile.ApplicationUserId != userId)
            {
                return NotFound(); // Or Forbid()
            }

            _context.TravelAgentProfiles.Remove(travelAgentProfile);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool TravelAgentProfileExists(int id)
        {
            return _context.TravelAgentProfiles.Any(e => e.Id == id);
        }
    }
}

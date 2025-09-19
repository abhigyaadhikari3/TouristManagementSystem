using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TourismManagementSystem.Data;
using TourismManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using TourismManagementSystem.Constants;

namespace TourismManagementSystem.Controllers
{
    [Authorize(Roles = Roles.Tourist)]
    public class FeedbackController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public FeedbackController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Feedback/Create?tourId=X
        public async Task<IActionResult> Create(int? tourId)
        {
            if (tourId == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var tour = await _context.Tours.FirstOrDefaultAsync(t => t.Id == tourId);
            if (tour == null) return NotFound("Tour not found.");

            // Check if the user has already submitted feedback for this tour
            var existingFeedback = await _context.Feedbacks
                                                 .FirstOrDefaultAsync(f => f.TourId == tourId.Value && f.ApplicationUserId == userId);
            if (existingFeedback != null)
            {
                TempData["ErrorMessage"] = "You have already submitted feedback for this tour.";
                return RedirectToAction("Details", "PublicTour", new { id = tourId }); // Redirect with error
            }

            var feedback = new Feedback
            {
                TourId = tourId.Value,
                ApplicationUserId = userId,
                ReviewDate = DateTime.UtcNow
            };

            ViewData["TourTitle"] = tour.Title;
            ViewData["TourId"] = tour.Id;

            return View(feedback);
        }

        // POST: Feedback/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TourId,Rating,Comment")] Feedback feedback)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var tour = await _context.Tours.FirstOrDefaultAsync(t => t.Id == feedback.TourId);
            if (tour == null) return NotFound("Tour not found.");

            // CRITICAL: Check for existing feedback here again for POST to prevent duplicate submission
            var existingFeedback = await _context.Feedbacks
                                                 .FirstOrDefaultAsync(f => f.TourId == feedback.TourId && f.ApplicationUserId == userId);
            if (existingFeedback != null)
            {
                ModelState.AddModelError(string.Empty, "You have already submitted feedback for this tour.");
                ViewData["TourTitle"] = tour.Title;
                ViewData["TourId"] = tour.Id;
                TempData["ErrorMessage"] = "You have already submitted feedback for this tour."; // Also set TempData for this case
                return View(feedback);
            }

            feedback.ApplicationUserId = userId;
            feedback.ReviewDate = DateTime.UtcNow;

            // We are not binding these, so remove from ModelState to prevent "field is required" errors
            ModelState.Remove(nameof(feedback.ApplicationUser));
            ModelState.Remove(nameof(feedback.Tour));
            ModelState.Remove(nameof(feedback.ApplicationUserId));

            if (ModelState.IsValid)
            {
                _context.Add(feedback);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Your feedback has been submitted successfully!";
                return RedirectToAction("Details", "PublicTour", new { id = feedback.TourId }); // Redirect back to tour details
            }

            // If ModelState is invalid, re-display the form with errors
            ViewData["TourTitle"] = tour.Title;
            ViewData["TourId"] = tour.Id;
            // Important: Ensure ModelState errors are visible in the view.
            return View(feedback);
        }
    }
}
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TourismManagementSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using TourismManagementSystem.Constants;
using TourismManagementSystem.Models;
using System.Collections.Generic;

namespace TourismManagementSystem.Controllers
{
    // Only Travel Agents can access reports
    [Authorize(Roles = Roles.TravelAgent)]
    public class ReportController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ReportController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Report (Displays a summary of bookings for the agent's tours)
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);

            if (travelAgentProfile == null)
            {
                TempData["ErrorMessage"] = "You must create a Travel Agent Profile before viewing reports.";
                return RedirectToAction("Index", "TravelAgentProfile");
            }

            // Get all tours for the current agent
            var agentTours = await _context.Tours
                                           .Where(t => t.TravelAgentProfileId == travelAgentProfile.Id)
                                           .Select(t => t.Id)
                                           .ToListAsync();

            // Get all bookings for these tours, including related data
            var bookings = await _context.Bookings
                                         .Include(b => b.Tour)
                                         .Include(b => b.TourDate)
                                         .Include(b => b.ApplicationUser)
                                         .Where(b => agentTours.Contains(b.TourId))
                                         .OrderByDescending(b => b.BookingDate)
                                         .ToListAsync();

            // You can perform further aggregation here if needed,
            // but for a "detailed report," displaying the list is a good start.
            return View(bookings);
        }

        // GET: Report/TourBookings/5 (Detailed report for a specific tour)
        public async Task<IActionResult> TourBookings(int? tourId)
        {
            if (tourId == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            var tour = await _context.Tours
                                     .Include(t => t.TravelAgentProfile)
                                     .FirstOrDefaultAsync(t => t.Id == tourId && t.TravelAgentProfileId == travelAgentProfile.Id);

            if (tour == null) return NotFound("Tour not found or you do not own this tour.");

            var tourBookings = await _context.Bookings
                                             .Include(b => b.ApplicationUser)
                                             .Include(b => b.TourDate)
                                             .Where(b => b.TourId == tourId)
                                             .OrderByDescending(b => b.BookingDate)
                                             .ToListAsync();

            ViewData["TourTitle"] = tour.Title;
            ViewData["TourId"] = tour.Id;

            return View(tourBookings);
        }
    }
}
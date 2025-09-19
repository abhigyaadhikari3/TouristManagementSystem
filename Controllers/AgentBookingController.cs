using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TourismManagementSystem.Data;
using TourismManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using TourismManagementSystem.Constants;

namespace TourismManagementSystem.Controllers
{
    // Restrict access to this controller to users with the "TravelAgent" role
    [Authorize(Roles = Roles.TravelAgent)]
    public class AgentBookingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AgentBookingController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

       
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);

            if (travelAgentProfile == null)
            {
                TempData["ErrorMessage"] = "You must create a Travel Agent Profile before managing bookings.";
                return RedirectToAction("Index", "TravelAgentProfile");
            }

            // Get bookings where the associated Tour belongs to this Travel Agent Profile
            var agentBookings = await _context.Bookings
                                              .Include(b => b.ApplicationUser)
                                              .Include(b => b.Tour)
                                                  .ThenInclude(t => t.TravelAgentProfile)
                                              .Include(b => b.TourDate)
                                              .Where(b => b.Tour.TravelAgentProfileId == travelAgentProfile.Id)
                                              .OrderByDescending(b => b.BookingDate)
                                              .ToListAsync();

            return View(agentBookings);
        }

        // GET: AgentBooking/Details/5 (Shows details of a specific booking for one of the agent's tours)
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            var booking = await _context.Bookings
                .Include(b => b.ApplicationUser)
                .Include(b => b.Tour)
                    .ThenInclude(t => t.TravelAgentProfile) // Include to check ownership
                .Include(b => b.TourDate)
                .FirstOrDefaultAsync(m => m.Id == id && m.Tour.TravelAgentProfileId == travelAgentProfile.Id); // Check ownership

            if (booking == null) return NotFound();

            return View(booking);
        }

        // GET: AgentBooking/Edit/5 (Allows agent to update booking Status and PaymentStatus)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            var booking = await _context.Bookings
                                        .Include(b => b.Tour) // Include tour to check ownership
                                        .Include(b => b.TourDate)
                                        .Include(b => b.ApplicationUser)
                                        .FirstOrDefaultAsync(b => b.Id == id && b.Tour.TravelAgentProfileId == travelAgentProfile.Id); // Check ownership

            if (booking == null) return NotFound();

            // Populate SelectLists for Status and PaymentStatus enums
            ViewData["BookingStatusOptions"] = new SelectList(Enum.GetValues(typeof(BookingStatus)));
            ViewData["PaymentStatusOptions"] = new SelectList(Enum.GetValues(typeof(PaymentStatus)));

            return View(booking);
        }

        // POST: AgentBooking/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Status,PaymentStatus")] Booking booking) // Only bind mutable status fields
        {
            if (id != booking.Id) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var travelAgentProfile = await _context.TravelAgentProfiles
                                                   .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (travelAgentProfile == null) return Forbid();

            // Load the existing booking from the database to preserve non-editable fields
            var existingBooking = await _context.Bookings
                                                .Include(b => b.Tour)
                                                .Include(b => b.TourDate)
                                                .Include(b => b.ApplicationUser)
                                                .FirstOrDefaultAsync(b => b.Id == id && b.Tour.TravelAgentProfileId == travelAgentProfile.Id);

            if (existingBooking == null) return NotFound();

            // Update only the allowed fields from the bound model
            existingBooking.Status = booking.Status;
            existingBooking.PaymentStatus = booking.PaymentStatus;

            // Remove navigation properties from ModelState validation
            ModelState.Remove(nameof(existingBooking.ApplicationUser));
            ModelState.Remove(nameof(existingBooking.Tour));
            ModelState.Remove(nameof(existingBooking.TourDate));
            ModelState.Remove(nameof(existingBooking.ApplicationUserId));
            ModelState.Remove(nameof(existingBooking.BookingDate));
            ModelState.Remove(nameof(existingBooking.NumberOfParticipants));
            ModelState.Remove(nameof(existingBooking.TotalPrice));
            ModelState.Remove(nameof(existingBooking.TourId));
            ModelState.Remove(nameof(existingBooking.TourDateId));

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(existingBooking); // Update the existing tracked entity
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Booking status updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BookingExists(existingBooking.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }

            // Repopulate SelectLists for Status and PaymentStatus enums if validation fails
            ViewData["BookingStatusOptions"] = new SelectList(Enum.GetValues(typeof(BookingStatus)));
            ViewData["PaymentStatusOptions"] = new SelectList(Enum.GetValues(typeof(PaymentStatus)));
            return View(existingBooking); // Return the existing booking with updated Status/PaymentStatus values
        }

     

        private bool BookingExists(int id)
        {
            return _context.Bookings.Any(e => e.Id == id);
        }
    }
}
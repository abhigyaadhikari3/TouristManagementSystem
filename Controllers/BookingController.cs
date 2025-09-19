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
    [Authorize(Roles = Roles.Tourist)]
    public class BookingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public BookingController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Booking (Lists bookings for the current tourist - Booking History)
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var myBookings = await _context.Bookings
                                           .Include(b => b.ApplicationUser)
                                           .Include(b => b.Tour)
                                           .Include(b => b.TourDate)
                                           .Where(b => b.ApplicationUserId == userId)
                                           .OrderByDescending(b => b.BookingDate)
                                           .ToListAsync();

            return View(myBookings);
        }

        // GET: Booking/Details/5 (Shows details of a specific booking for the current tourist)
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var booking = await _context.Bookings
                .Include(b => b.ApplicationUser)
                .Include(b => b.Tour)
                .Include(b => b.TourDate)
                .FirstOrDefaultAsync(m => m.Id == id && m.ApplicationUserId == userId);

            if (booking == null) return NotFound();

            return View(booking);
        }

        // GET: Booking/Create?tourId=X&tourDateId=Y (Initiates a new booking)
        public async Task<IActionResult> Create(int tourId, int tourDateId)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var tour = await _context.Tours.FirstOrDefaultAsync(t => t.Id == tourId);
            var tourDate = await _context.TourDates.FirstOrDefaultAsync(td => td.Id == tourDateId && td.TourId == tourId && td.IsAvailable && td.Capacity > 0);

            if (tour == null || tourDate == null)
            {
                TempData["ErrorMessage"] = "Selected tour or date is not valid or available.";
                return RedirectToAction("Details", "PublicTour", new { id = tourId });
            }

            var booking = new Booking
            {
                TourId = tourId,
                TourDateId = tourDateId,
                Tour = tour,
                TourDate = tourDate,
                ApplicationUserId = userId,
                BookingDate = DateTime.UtcNow,
                NumberOfParticipants = 1,
                TotalPrice = tour.Price
            };

            ViewData["TourTitle"] = tour.Title;
            ViewData["TourDate"] = tourDate.Date.ToShortDateString();
            ViewData["TourPrice"] = tour.Price;
            ViewData["RemainingCapacity"] = tourDate.Capacity;

            return View(booking);
        }

        // POST: Booking/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TourId,TourDateId,NumberOfParticipants")] Booking booking)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var tour = await _context.Tours.FirstOrDefaultAsync(t => t.Id == booking.TourId);
            var tourDate = await _context.TourDates.FirstOrDefaultAsync(td => td.Id == booking.TourDateId && td.TourId == booking.TourId && td.IsAvailable);

            if (tour == null || tourDate == null)
            {
                ModelState.AddModelError(string.Empty, "Selected tour or date is no longer valid or available.");
                ViewData["TourTitle"] = tour?.Title ?? "Unknown Tour";
                ViewData["TourDate"] = tourDate?.Date.ToShortDateString() ?? "Unknown Date";
                ViewData["TourPrice"] = tour?.Price ?? 0;
                ViewData["RemainingCapacity"] = tourDate?.Capacity ?? 0;
                return View(booking);
            }

            if (booking.NumberOfParticipants <= 0 || booking.NumberOfParticipants > tourDate.Capacity)
            {
                ModelState.AddModelError(nameof(booking.NumberOfParticipants), $"Please enter a number between 1 and {tourDate.Capacity}.");
                ViewData["TourTitle"] = tour.Title;
                ViewData["TourDate"] = tourDate.Date.ToShortDateString();
                ViewData["TourPrice"] = tour.Price;
                ViewData["RemainingCapacity"] = tourDate.Capacity;
                return View(booking);
            }

            booking.ApplicationUserId = userId;
            booking.BookingDate = DateTime.UtcNow;
            booking.Status = BookingStatus.Pending;
            booking.PaymentStatus = PaymentStatus.Pending;
            booking.TotalPrice = tour.Price * booking.NumberOfParticipants;

            ModelState.Remove(nameof(booking.ApplicationUser));
            ModelState.Remove(nameof(booking.Tour));
            ModelState.Remove(nameof(booking.TourDate));
            ModelState.Remove(nameof(booking.ApplicationUserId));

            if (ModelState.IsValid)
            {
                tourDate.Capacity -= booking.NumberOfParticipants;
                if (tourDate.Capacity == 0)
                {
                    tourDate.IsAvailable = false;
                }
                _context.Update(tourDate);

                _context.Add(booking);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Your booking has been successfully placed!";
                return RedirectToAction(nameof(Index));
            }

            ViewData["TourTitle"] = tour.Title;
            ViewData["TourDate"] = tourDate.Date.ToShortDateString();
            ViewData["TourPrice"] = tour.Price;
            ViewData["RemainingCapacity"] = tourDate.Capacity;
            return View(booking);
        }

        // GET: Booking/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var booking = await _context.Bookings
                                        .Include(b => b.Tour)
                                        .Include(b => b.TourDate)
                                        .FirstOrDefaultAsync(b => b.Id == id && b.ApplicationUserId == userId);
            if (booking == null) return NotFound();

            // Pass necessary data for view display
            ViewData["TourTitle"] = booking.Tour.Title;
            ViewData["TourDateValue"] = booking.TourDate.Date.ToShortDateString();

            return View(booking);
        }

        // POST: Booking/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,NumberOfParticipants")] Booking booking)
        {
            if (id != booking.Id) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            // Load the existing booking to get current state and ensure ownership
            var existingBooking = await _context.Bookings
                                               .Include(b => b.Tour)
                                               .Include(b => b.TourDate)
                                               .FirstOrDefaultAsync(b => b.Id == id && b.ApplicationUserId == userId);
            if (existingBooking == null) return NotFound();

            // Store old participants count for capacity calculation
            int oldParticipants = existingBooking.NumberOfParticipants;
            int newParticipants = booking.NumberOfParticipants;

            // Validate NumberOfParticipants against total available capacity (original capacity + old participants)
            int totalAvailableSpots = existingBooking.TourDate.Capacity + oldParticipants;
            if (newParticipants <= 0 || newParticipants > totalAvailableSpots)
            {
                ModelState.AddModelError(nameof(booking.NumberOfParticipants), $"Number of participants must be between 1 and {totalAvailableSpots} (total available for this date).");
                ViewData["TourTitle"] = existingBooking.Tour.Title;
                ViewData["TourDateValue"] = existingBooking.TourDate.Date.ToShortDateString();
                return View(existingBooking); // Return existing booking to preserve other details for redisplay
            }

            // Calculate capacity change
            int participantsDifference = newParticipants - oldParticipants;

            // Update TourDate capacity
            existingBooking.TourDate.Capacity -= participantsDifference;
            existingBooking.TourDate.IsAvailable = existingBooking.TourDate.Capacity > 0;

            // Update booking details
            existingBooking.NumberOfParticipants = newParticipants;
            existingBooking.TotalPrice = existingBooking.Tour.Price * newParticipants;
            // Status and PaymentStatus are intentionally not user-editable here.

            // Explicitly mark TourDate as modified if it was already tracked, though Update() usually handles this
            _context.Entry(existingBooking.TourDate).State = EntityState.Modified;
            _context.Entry(existingBooking).State = EntityState.Modified;

            // Remove navigation properties from ModelState validation (they are not client-editable)
            ModelState.Remove(nameof(existingBooking.ApplicationUser));
            ModelState.Remove(nameof(existingBooking.Tour));
            ModelState.Remove(nameof(existingBooking.TourDate));
            ModelState.Remove(nameof(existingBooking.ApplicationUserId));
            ModelState.Remove(nameof(existingBooking.BookingDate));
            ModelState.Remove(nameof(existingBooking.TotalPrice));
            ModelState.Remove(nameof(existingBooking.Status));
            ModelState.Remove(nameof(existingBooking.PaymentStatus));
            ModelState.Remove(nameof(existingBooking.TourId));
            ModelState.Remove(nameof(existingBooking.TourDateId));

            if (ModelState.IsValid)
            {
                try
                {
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Booking updated successfully!";
                    return RedirectToAction(nameof(Index)); // Redirect to Index to show updated list and TempData
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BookingExists(booking.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }

            // If model state is not valid, re-display the form
            // Repopulate ViewData for the view if returning with error
            ViewData["TourTitle"] = existingBooking.Tour.Title;
            ViewData["TourDateValue"] = existingBooking.TourDate.Date.ToShortDateString();
            return View(existingBooking);
        }

        // GET: Booking/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var booking = await _context.Bookings
                .Include(b => b.ApplicationUser)
                .Include(b => b.Tour)
                .Include(b => b.TourDate)
                .FirstOrDefaultAsync(m => m.Id == id && m.ApplicationUserId == userId);

            if (booking == null) return NotFound();

            ViewData["TourTitle"] = booking.Tour.Title;
            ViewData["TourDateValue"] = booking.TourDate.Date.ToShortDateString();

            return View(booking);
        }

        // POST: Booking/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null) return Unauthorized();

            var booking = await _context.Bookings.Include(b => b.TourDate)
                                              .FirstOrDefaultAsync(b => b.Id == id && b.ApplicationUserId == userId);
            if (booking == null) return NotFound();

            if (booking.TourDate != null)
            {
                booking.TourDate.Capacity += booking.NumberOfParticipants;
                booking.TourDate.IsAvailable = true;
                _context.Update(booking.TourDate);
            }

            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Your booking has been cancelled and capacity restored.";
            return RedirectToAction(nameof(Index));
        }

        private bool BookingExists(int id)
        {
            return _context.Bookings.Any(e => e.Id == id);
        }
    }
}
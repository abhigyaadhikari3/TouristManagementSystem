using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore; // Added for Entity Framework Core
using Microsoft.Extensions.Logging;
using TourismManagementSystem.Data;    // Added for ApplicationDbContext
using TourismManagementSystem.Models; // Added for Tour and ErrorViewModel

namespace TourismManagementSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context; // Injected ApplicationDbContext

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context) // Add ApplicationDbContext to constructor
        {
            _logger = logger;
            _context = context; // Initialize it
        }

        // GET: Home/Index
        public async Task<IActionResult> Index()
        {
            // Fetch some tours to display on the homepage
            // You can customize this query to show "featured" tours, latest tours, etc.
            var tours = await _context.Tours
                                      .Include(t => t.TravelAgentProfile)
                                          .ThenInclude(tp => tp.ApplicationUser)
                                      .Include(t => t.Feedbacks) // Include feedbacks for average rating if displayed
                                      .Take(3) // Example: show top 3 tours
                                      .ToListAsync();

            return View(tours); // Pass the list of tours to the view
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
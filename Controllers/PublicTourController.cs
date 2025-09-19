using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TourismManagementSystem.Data;
using Microsoft.AspNetCore.Authorization;

namespace TourismManagementSystem.Controllers
{
    [AllowAnonymous]
    public class PublicTourController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PublicTourController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: PublicTour (Displays a list of all available tours)
        public async Task<IActionResult> Index()
        {
            var tours = await _context.Tours
                                      .Include(t => t.TravelAgentProfile)
                                          .ThenInclude(tp => tp.ApplicationUser)
                                      .ToListAsync();
            return View(tours);
        }

        // GET: PublicTour/Details/5 (Displays details of a specific tour, including feedback)
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tour = await _context.Tours
                .Include(t => t.TravelAgentProfile)
                    .ThenInclude(tp => tp.ApplicationUser)
                .Include(t => t.TourDates.Where(td => td.IsAvailable).OrderBy(td => td.Date))
                // CRITICAL: Ensure Feedbacks and its associated ApplicationUser are eagerly loaded
                .Include(t => t.Feedbacks)
                    .ThenInclude(f => f.ApplicationUser) // This is essential for displaying feedback author's name/email
                .FirstOrDefaultAsync(m => m.Id == id);

            if (tour == null)
            {
                return NotFound();
            }

            return View(tour);
        }
    }
}
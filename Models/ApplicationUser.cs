using Microsoft.AspNetCore.Identity; 
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace TourismManagementSystem.Models 
{
   
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string FirstName { get; set; }

        [Required]
        [StringLength(100)]
        public string LastName { get; set; }

        // Navigation property for TravelAgentProfile (one-to-one relationship)
        public TravelAgentProfile TravelAgentProfile { get; set; }

        // Navigation property for Bookings (one-to-many relationship)
        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

        // Navigation property for Feedback (one-to-many relationship)
        public ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();

      
    }
}
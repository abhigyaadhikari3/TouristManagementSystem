using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;

namespace TourismManagementSystem.Models
{
    public class Tour
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; }

        [StringLength(2000)]
        public string Description { get; set; }

        [Required]
        [StringLength(100)]
        public string Destination { get; set; }

        [Required]
        [StringLength(50)]
        public string Duration { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        [Required]
        public decimal Price { get; set; }

        [Display(Name = "Max Group Size")]
        [Required]
        public int MaxGroupSize { get; set; }

        [StringLength(500)]
        [Display(Name = "Image URL")]
        public string ImageUrl { get; set; }

        public int TravelAgentProfileId { get; set; }
        [ForeignKey("TravelAgentProfileId")]
        public TravelAgentProfile TravelAgentProfile { get; set; }

        public ICollection<TourDate> TourDates { get; set; } = new List<TourDate>();
        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
        public ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();
    }
}
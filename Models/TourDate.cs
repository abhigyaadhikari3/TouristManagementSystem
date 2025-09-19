using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;

namespace TourismManagementSystem.Models
{
    public class TourDate
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime Date { get; set; }

        [Required]
        [Range(0, int.MaxValue, ErrorMessage = "Capacity cannot be negative.")]// Can be 0 if fully booked
        public int Capacity { get; set; }

        [Display(Name = "Is Available")]
        public bool IsAvailable { get; set; } = true;

        public int TourId { get; set; }
        [ForeignKey("TourId")]
        public Tour Tour { get; set; }

        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    }
}

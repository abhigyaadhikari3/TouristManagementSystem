using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TourismManagementSystem.Models
{
    public enum BookingStatus
    {
        Pending,
        Confirmed,
        Cancelled
    }

    public enum PaymentStatus
    {
        Pending,
        Paid,
        Refunded
    }

    public class Booking
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime BookingDate { get; set; } = DateTime.UtcNow;

        [Display(Name = "Number of Participants")]
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Number of participants must be at least 1.")]
        public int NumberOfParticipants { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        [Display(Name = "Total Price")]
        [Required]
        public decimal TotalPrice { get; set; }

        [Required]
        public BookingStatus Status { get; set; } = BookingStatus.Pending;
        [Required]
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

        public string ApplicationUserId { get; set; }
        [ForeignKey("ApplicationUserId")]
        public ApplicationUser ApplicationUser { get; set; } // Now ApplicationUser is in the same Models namespace

        public int TourId { get; set; }
        [ForeignKey("TourId")]
        public Tour Tour { get; set; }

        public int TourDateId { get; set; }
        [ForeignKey("TourDateId")]
        public TourDate TourDate { get; set; }
    }
}
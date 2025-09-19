using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;

namespace TourismManagementSystem.Models
{
    public class TravelAgentProfile
    {
        [Key]
        public int Id { get; set; }

        public string ApplicationUserId { get; set; }
        [ForeignKey("ApplicationUserId")]
        public ApplicationUser ApplicationUser { get; set; }

        [StringLength(200)]
        [Display(Name = "Agency Name")]
        public string AgencyName { get; set; }

        [StringLength(1000)]
        public string Bio { get; set; }

        [Display(Name = "Years of Experience")]
        public int YearsOfExperience { get; set; }

        [StringLength(100)]
        [Display(Name = "Contact Person")]
        public string ContactPerson { get; set; }

        [StringLength(20)]
        public string ABN { get; set; }

        [StringLength(500)]
        [Display(Name = "Profile Image URL")]
        public string ProfileImageUrl { get; set; }

        public ICollection<Tour> Tours { get; set; } = new List<Tour>();
    }
}
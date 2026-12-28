using System.ComponentModel.DataAnnotations;
using JobInternshipPortal.Data;

namespace JobInternshipPortal.Models
{
    public class CompanyProfile
    {
        public int Id { get; set; }

        // Which login account this company belongs to
        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required]
        [StringLength(150)]
        [Display(Name = "Company name")]
        public string CompanyName { get; set; } = string.Empty;

        [StringLength(200)]
        [Url]
        public string? Website { get; set; }

        [StringLength(150)]
        public string? Location { get; set; }

        [StringLength(2000)]
        public string? Description { get; set; }
    }
}
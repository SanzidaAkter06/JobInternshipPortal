using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using JobInternshipPortal.Data;

namespace JobInternshipPortal.Models
{
    public class StudentProfile
    {
        public int Id { get; set; }

        // Which login account this student belongs to
        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(150)]
        public string? University { get; set; }

        [StringLength(100)]
        public string? Department { get; set; }

        [Range(0.0, 4.0)]
        [Column(TypeName = "decimal(3,2)")]
        public decimal? CGPA { get; set; }

        [StringLength(500)]
        public string? Skills { get; set; }

        // Where the uploaded CV (PDF) file is saved
        [Display(Name = "CV")]
        public string? CvPath { get; set; }
    }
}
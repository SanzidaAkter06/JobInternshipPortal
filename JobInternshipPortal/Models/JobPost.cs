using System.ComponentModel.DataAnnotations;

namespace JobInternshipPortal.Models
{
    public enum JobType
    {
        Job,
        Internship
    }

    public class JobPost
    {
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Type")]
        public JobType Type { get; set; } = JobType.Job;

        [Required]
        [StringLength(150)]
        public string Location { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Salary / Stipend")]
        public string? Salary { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime Deadline { get; set; }

        [Required]
        [StringLength(4000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(4000)]
        public string? Requirements { get; set; }

        [Display(Name = "Posted on")]
        public DateTime PostedAt { get; set; } = DateTime.Now;

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        // Which company posted this job
        public int CompanyProfileId { get; set; }
        public CompanyProfile? CompanyProfile { get; set; }

        // Which category this job belongs to
        [Display(Name = "Category")]
        public int CategoryId { get; set; }
        public Category? Category { get; set; }
    }
}
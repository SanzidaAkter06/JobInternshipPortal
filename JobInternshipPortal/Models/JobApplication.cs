using System.ComponentModel.DataAnnotations;

namespace JobInternshipPortal.Models
{
    public enum ApplicationStatus
    {
        Pending,
        Shortlisted,
        Accepted,
        Rejected
    }

    public class JobApplication
    {
        public int Id { get; set; }

        // Which job the student applied to
        public int JobPostId { get; set; }
        public JobPost? JobPost { get; set; }

        // Which student applied
        public int StudentProfileId { get; set; }
        public StudentProfile? StudentProfile { get; set; }

        [StringLength(2000)]
        [Display(Name = "Cover letter")]
        public string? CoverLetter { get; set; }

        [Display(Name = "Applied on")]
        public DateTime AppliedAt { get; set; } = DateTime.Now;

        public ApplicationStatus Status { get; set; } = ApplicationStatus.Pending;
    }
}
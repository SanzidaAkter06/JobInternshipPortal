using JobInternshipPortal.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace JobInternshipPortal.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Each line below becomes a table in the database
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<CompanyProfile> CompanyProfiles => Set<CompanyProfile>();
        public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
        public DbSet<JobPost> JobPosts => Set<JobPost>();
        public DbSet<JobApplication> JobApplications => Set<JobApplication>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // One login account can have only one company profile
            builder.Entity<CompanyProfile>()
                .HasIndex(c => c.UserId)
                .IsUnique();

            // One login account can have only one student profile
            builder.Entity<StudentProfile>()
                .HasIndex(s => s.UserId)
                .IsUnique();

            // A student can apply to the same job only once
            builder.Entity<JobApplication>()
                .HasIndex(a => new { a.JobPostId, a.StudentProfileId })
                .IsUnique();

            // A category that still has job posts cannot be deleted
            builder.Entity<JobPost>()
                .HasOne(j => j.Category)
                .WithMany()
                .HasForeignKey(j => j.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Prevents SQL Server's "multiple cascade paths" error
            builder.Entity<JobApplication>()
                .HasOne(a => a.StudentProfile)
                .WithMany()
                .HasForeignKey(a => a.StudentProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            // Starting categories, added to the database automatically
            builder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Software Development" },
                new Category { Id = 2, Name = "Data & AI" },
                new Category { Id = 3, Name = "UI/UX Design" },
                new Category { Id = 4, Name = "Quality Assurance" },
                new Category { Id = 5, Name = "Marketing" },
                new Category { Id = 6, Name = "Accounting & Finance" }
            );
        }
    }
}
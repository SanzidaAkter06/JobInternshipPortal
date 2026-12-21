using JobInternshipPortal.Data;
using JobInternshipPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobInternshipPortal.Controllers
{
    // Only accounts with the Student role can open these pages
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        private const long MaxCvSize = 5 * 1024 * 1024; // 5 MB

        public StudentController(ApplicationDbContext context,
                                 UserManager<ApplicationUser> userManager,
                                 IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        // ===== Helpers =====

        // Folder where CV files are kept (outside wwwroot, so they are not public)
        private string CvFolder => Path.Combine(_env.ContentRootPath, "App_Data", "cvs");

        // Finds the student profile of the logged-in user
        private async Task<StudentProfile?> GetMyProfileAsync()
        {
            var userId = _userManager.GetUserId(User);
            return await _context.StudentProfiles.FirstOrDefaultAsync(s => s.UserId == userId);
        }

        // ===== Profile =====

        // GET: /Student/Profile
        public async Task<IActionResult> Profile()
        {
            var profile = await GetMyProfileAsync();
            return View(profile ?? new StudentProfile());
        }

        // POST: /Student/Profile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(StudentProfile input, IFormFile? cvFile)
        {
            var userId = _userManager.GetUserId(User)!;
            ModelState.Remove(nameof(StudentProfile.UserId));

            // Check the uploaded CV (only PDF, max 5 MB)
            if (cvFile != null && cvFile.Length > 0)
            {
                var extension = Path.GetExtension(cvFile.FileName).ToLowerInvariant();
                if (extension != ".pdf")
                {
                    ModelState.AddModelError("cvFile", "Only PDF files are allowed.");
                }
                else if (cvFile.Length > MaxCvSize)
                {
                    ModelState.AddModelError("cvFile", "The CV must be smaller than 5 MB.");
                }
            }

            var profile = await GetMyProfileAsync();

            if (!ModelState.IsValid)
            {
                input.CvPath = profile?.CvPath;
                return View(input);
            }

            if (profile == null)
            {
                profile = new StudentProfile { UserId = userId };
                _context.StudentProfiles.Add(profile);
            }

            profile.FullName = input.FullName;
            profile.University = input.University;
            profile.Department = input.Department;
            profile.CGPA = input.CGPA;
            profile.Skills = input.Skills;

            // Save the new CV file with a random name
            if (cvFile != null && cvFile.Length > 0)
            {
                Directory.CreateDirectory(CvFolder);
                var newFileName = $"{Guid.NewGuid()}.pdf";

                using (var stream = new FileStream(Path.Combine(CvFolder, newFileName), FileMode.Create))
                {
                    await cvFile.CopyToAsync(stream);
                }

                // Delete the old CV file, if there was one
                if (!string.IsNullOrEmpty(profile.CvPath))
                {
                    var oldPath = Path.Combine(CvFolder, profile.CvPath);
                    if (System.IO.File.Exists(oldPath))
                    {
                        System.IO.File.Delete(oldPath);
                    }
                }

                profile.CvPath = newFileName;
            }

            await _context.SaveChangesAsync();

            TempData["Message"] = "Profile saved successfully.";
            return RedirectToAction(nameof(Profile));
        }

        // GET: /Student/MyCv  (student views their own CV)
        public async Task<IActionResult> MyCv()
        {
            var profile = await GetMyProfileAsync();
            if (profile == null || string.IsNullOrEmpty(profile.CvPath)) return NotFound();

            var path = Path.Combine(CvFolder, profile.CvPath);
            if (!System.IO.File.Exists(path)) return NotFound();

            return PhysicalFile(path, "application/pdf");
        }

        // ===== Applications =====

        // POST: /Student/Apply
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(int jobPostId, string? coverLetter)
        {
            var profile = await GetMyProfileAsync();
            if (profile == null)
            {
                TempData["Message"] = "Please complete your profile before applying.";
                return RedirectToAction(nameof(Profile));
            }

            var job = await _context.JobPosts.FirstOrDefaultAsync(j => j.Id == jobPostId && j.IsActive);
            if (job == null) return NotFound();

            if (job.Deadline.Date < DateTime.Today)
            {
                TempData["Error"] = "The deadline for this post has passed.";
                return RedirectToAction("Details", "Jobs", new { id = jobPostId });
            }

            bool alreadyApplied = await _context.JobApplications
                .AnyAsync(a => a.JobPostId == jobPostId && a.StudentProfileId == profile.Id);
            if (alreadyApplied)
            {
                TempData["Error"] = "You have already applied to this post.";
                return RedirectToAction("Details", "Jobs", new { id = jobPostId });
            }

            if (coverLetter != null && coverLetter.Length > 2000)
            {
                coverLetter = coverLetter.Substring(0, 2000);
            }

            _context.JobApplications.Add(new JobApplication
            {
                JobPostId = jobPostId,
                StudentProfileId = profile.Id,
                CoverLetter = coverLetter,
                AppliedAt = DateTime.Now,
                Status = ApplicationStatus.Pending
            });
            await _context.SaveChangesAsync();

            TempData["Message"] = "Application submitted! You can track its status here.";
            return RedirectToAction(nameof(MyApplications));
        }

        // GET: /Student/MyApplications
        public async Task<IActionResult> MyApplications()
        {
            var profile = await GetMyProfileAsync();
            if (profile == null)
            {
                TempData["Message"] = "Please complete your profile first.";
                return RedirectToAction(nameof(Profile));
            }

            var applications = await _context.JobApplications
                .Include(a => a.JobPost)
                    .ThenInclude(j => j!.CompanyProfile)
                .Where(a => a.StudentProfileId == profile.Id)
                .OrderByDescending(a => a.AppliedAt)
                .ToListAsync();

            return View(applications);
        }

        // POST: /Student/Withdraw/5  (only while Pending)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Withdraw(int id)
        {
            var profile = await GetMyProfileAsync();
            if (profile == null) return NotFound();

            var application = await _context.JobApplications
                .FirstOrDefaultAsync(a => a.Id == id && a.StudentProfileId == profile.Id);
            if (application == null) return NotFound();

            if (application.Status != ApplicationStatus.Pending)
            {
                TempData["Error"] = "Only pending applications can be withdrawn.";
                return RedirectToAction(nameof(MyApplications));
            }

            _context.JobApplications.Remove(application);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Application withdrawn.";
            return RedirectToAction(nameof(MyApplications));
        }
    }
}
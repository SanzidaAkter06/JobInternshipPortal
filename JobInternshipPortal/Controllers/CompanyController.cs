using JobInternshipPortal.Data;
using JobInternshipPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace JobInternshipPortal.Controllers
{
    // Only accounts with the Company role can open these pages
    [Authorize(Roles = "Company")]
    public class CompanyController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public CompanyController(ApplicationDbContext context,
                                 UserManager<ApplicationUser> userManager,
                                 IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        // ===== Helper methods =====

        // Finds the company profile of the logged-in user
        private async Task<CompanyProfile?> GetMyCompanyAsync()
        {
            var userId = _userManager.GetUserId(User);
            return await _context.CompanyProfiles.FirstOrDefaultAsync(c => c.UserId == userId);
        }

        // Finds a job post only if it belongs to the logged-in company
        private async Task<JobPost?> FindMyJobAsync(int id)
        {
            var company = await GetMyCompanyAsync();
            if (company == null) return null;

            return await _context.JobPosts
                .FirstOrDefaultAsync(j => j.Id == id && j.CompanyProfileId == company.Id);
        }

        // Finds an application only if it belongs to one of this company's posts
        private async Task<JobApplication?> FindMyApplicationAsync(int applicationId)
        {
            var company = await GetMyCompanyAsync();
            if (company == null) return null;

            return await _context.JobApplications
                .Include(a => a.StudentProfile)
                .Include(a => a.JobPost)
                .FirstOrDefaultAsync(a => a.Id == applicationId
                                       && a.JobPost!.CompanyProfileId == company.Id);
        }

        // Fills the Category dropdown
        private async Task LoadCategoriesAsync(int? selectedId = null)
        {
            var categories = await _context.Categories.OrderBy(c => c.Name).ToListAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", selectedId);
        }

        // ===== Company profile =====

        // GET: /Company/Profile
        public async Task<IActionResult> Profile()
        {
            var profile = await GetMyCompanyAsync();
            return View(profile ?? new CompanyProfile());
        }

        // POST: /Company/Profile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(CompanyProfile input)
        {
            var userId = _userManager.GetUserId(User)!;

            // UserId is filled in here, not from the form
            ModelState.Remove(nameof(CompanyProfile.UserId));
            if (!ModelState.IsValid)
            {
                return View(input);
            }

            var profile = await GetMyCompanyAsync();
            if (profile == null)
            {
                profile = new CompanyProfile { UserId = userId };
                _context.CompanyProfiles.Add(profile);
            }

            profile.CompanyName = input.CompanyName;
            profile.Website = input.Website;
            profile.Location = input.Location;
            profile.Description = input.Description;

            await _context.SaveChangesAsync();

            TempData["Message"] = "Company profile saved successfully.";
            return RedirectToAction(nameof(Profile));
        }

        // ===== Job posts =====

        // GET: /Company/MyJobs
        public async Task<IActionResult> MyJobs()
        {
            var company = await GetMyCompanyAsync();
            if (company == null)
            {
                TempData["Message"] = "Please complete your company profile first.";
                return RedirectToAction(nameof(Profile));
            }

            var jobs = await _context.JobPosts
                .Include(j => j.Category)
                .Where(j => j.CompanyProfileId == company.Id)
                .OrderByDescending(j => j.PostedAt)
                .ToListAsync();

            // How many students applied to each post
            ViewBag.ApplicantCounts = await _context.JobApplications
                .Where(a => a.JobPost!.CompanyProfileId == company.Id)
                .GroupBy(a => a.JobPostId)
                .ToDictionaryAsync(g => g.Key, g => g.Count());

            return View(jobs);
        }

        // GET: /Company/CreateJob
        public async Task<IActionResult> CreateJob()
        {
            if (await GetMyCompanyAsync() == null)
            {
                TempData["Message"] = "Please complete your company profile first.";
                return RedirectToAction(nameof(Profile));
            }

            await LoadCategoriesAsync();
            ViewData["FormAction"] = "CreateJob";
            ViewData["Title"] = "Post a new job";
            return View("JobForm", new JobPost { Deadline = DateTime.Today.AddDays(30) });
        }

        // POST: /Company/CreateJob
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateJob(JobPost input)
        {
            var company = await GetMyCompanyAsync();
            if (company == null) return RedirectToAction(nameof(Profile));

            if (input.Deadline.Date < DateTime.Today)
            {
                ModelState.AddModelError(nameof(JobPost.Deadline), "Deadline cannot be in the past.");
            }

            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync(input.CategoryId);
                ViewData["FormAction"] = "CreateJob";
                ViewData["Title"] = "Post a new job";
                return View("JobForm", input);
            }

            var job = new JobPost
            {
                Title = input.Title,
                Type = input.Type,
                Location = input.Location,
                Salary = input.Salary,
                Deadline = input.Deadline,
                Description = input.Description,
                Requirements = input.Requirements,
                CategoryId = input.CategoryId,
                CompanyProfileId = company.Id,
                PostedAt = DateTime.Now,
                IsActive = true
            };

            _context.JobPosts.Add(job);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Job posted successfully.";
            return RedirectToAction(nameof(MyJobs));
        }

        // GET: /Company/EditJob/5
        public async Task<IActionResult> EditJob(int id)
        {
            var job = await FindMyJobAsync(id);
            if (job == null) return NotFound();

            await LoadCategoriesAsync(job.CategoryId);
            ViewData["FormAction"] = "EditJob";
            ViewData["Title"] = "Edit job post";
            return View("JobForm", job);
        }

        // POST: /Company/EditJob/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditJob(int id, JobPost input)
        {
            var job = await FindMyJobAsync(id);
            if (job == null) return NotFound();

            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync(input.CategoryId);
                ViewData["FormAction"] = "EditJob";
                ViewData["Title"] = "Edit job post";
                input.Id = id;
                return View("JobForm", input);
            }

            job.Title = input.Title;
            job.Type = input.Type;
            job.Location = input.Location;
            job.Salary = input.Salary;
            job.Deadline = input.Deadline;
            job.Description = input.Description;
            job.Requirements = input.Requirements;
            job.CategoryId = input.CategoryId;
            job.IsActive = input.IsActive;

            await _context.SaveChangesAsync();

            TempData["Message"] = "Job post updated successfully.";
            return RedirectToAction(nameof(MyJobs));
        }

        // POST: /Company/DeleteJob/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteJob(int id)
        {
            var job = await FindMyJobAsync(id);
            if (job == null) return NotFound();

            _context.JobPosts.Remove(job);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Job post deleted.";
            return RedirectToAction(nameof(MyJobs));
        }

        // ===== Applicants (NEW) =====

        // GET: /Company/Applicants/5  (students who applied to post 5)
        public async Task<IActionResult> Applicants(int id)
        {
            var job = await FindMyJobAsync(id);
            if (job == null) return NotFound();

            var applications = await _context.JobApplications
                .Include(a => a.StudentProfile)
                .Where(a => a.JobPostId == id)
                .OrderByDescending(a => a.AppliedAt)
                .ToListAsync();

            ViewBag.Job = job;
            return View(applications);
        }

        // POST: /Company/UpdateStatus  (Pending / Shortlisted / Accepted / Rejected)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int applicationId, ApplicationStatus status)
        {
            if (!Enum.IsDefined(typeof(ApplicationStatus), status)) return BadRequest();

            var application = await FindMyApplicationAsync(applicationId);
            if (application == null) return NotFound();

            application.Status = status;
            await _context.SaveChangesAsync();

            TempData["Message"] = $"Status of {application.StudentProfile?.FullName} changed to {status}.";
            return RedirectToAction(nameof(Applicants), new { id = application.JobPostId });
        }

        // GET: /Company/ApplicantCv/5  (open the CV of applicant 5)
        public async Task<IActionResult> ApplicantCv(int id)
        {
            var application = await FindMyApplicationAsync(id);
            var cvPath = application?.StudentProfile?.CvPath;
            if (string.IsNullOrEmpty(cvPath)) return NotFound();

            var fullPath = Path.Combine(_env.ContentRootPath, "App_Data", "cvs", cvPath);
            if (!System.IO.File.Exists(fullPath)) return NotFound();

            return PhysicalFile(fullPath, "application/pdf");
        }
    }
}
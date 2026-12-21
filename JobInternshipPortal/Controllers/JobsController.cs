using JobInternshipPortal.Data;
using JobInternshipPortal.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace JobInternshipPortal.Controllers
{
    // Anyone can browse jobs, even without logging in
    public class JobsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public JobsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Jobs  (list with search and filters)
        public async Task<IActionResult> Index(string? keyword, string? location, JobType? type, int? categoryId)
        {
            // Only active posts whose deadline has not passed
            var query = _context.JobPosts
                .Include(j => j.CompanyProfile)
                .Include(j => j.Category)
                .Where(j => j.IsActive && j.Deadline >= DateTime.Today);

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(j => j.Title.Contains(keyword)
                                      || j.Description.Contains(keyword)
                                      || j.CompanyProfile!.CompanyName.Contains(keyword));
            }

            if (!string.IsNullOrWhiteSpace(location))
            {
                query = query.Where(j => j.Location.Contains(location));
            }

            if (type.HasValue)
            {
                query = query.Where(j => j.Type == type.Value);
            }

            if (categoryId.HasValue)
            {
                query = query.Where(j => j.CategoryId == categoryId.Value);
            }

            var jobs = await query.OrderByDescending(j => j.PostedAt).ToListAsync();

            // Keep the search values so the form still shows them
            ViewBag.Keyword = keyword;
            ViewBag.Location = location;
            ViewBag.Type = type;
            var categories = await _context.Categories.OrderBy(c => c.Name).ToListAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", categoryId);

            return View(jobs);
        }

        // GET: /Jobs/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var job = await _context.JobPosts
                .Include(j => j.CompanyProfile)
                .Include(j => j.Category)
                .FirstOrDefaultAsync(j => j.Id == id);

            if (job == null) return NotFound();

            // Can students still apply?
            ViewBag.IsOpen = job.IsActive && job.Deadline.Date >= DateTime.Today;

            // Extra information for a logged-in student
            ViewBag.HasProfile = false;
            ViewBag.HasCv = false;
            ViewBag.AlreadyApplied = false;

            if (User.IsInRole("Student"))
            {
                var userId = _userManager.GetUserId(User);
                var profile = await _context.StudentProfiles.FirstOrDefaultAsync(s => s.UserId == userId);

                if (profile != null)
                {
                    ViewBag.HasProfile = true;
                    ViewBag.HasCv = !string.IsNullOrEmpty(profile.CvPath);
                    ViewBag.AlreadyApplied = await _context.JobApplications
                        .AnyAsync(a => a.JobPostId == id && a.StudentProfileId == profile.Id);
                }
            }

            return View(job);
        }
    }
}
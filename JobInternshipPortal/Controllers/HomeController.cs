using System.Diagnostics;
using JobInternshipPortal.Data;
using JobInternshipPortal.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobInternshipPortal.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /  (home page)
        public async Task<IActionResult> Index()
        {
            var openPosts = _context.JobPosts
                .Where(j => j.IsActive && j.Deadline >= DateTime.Today);

            // Real numbers from the database
            ViewBag.OpenJobs = await openPosts.CountAsync(j => j.Type == JobType.Job);
            ViewBag.OpenInternships = await openPosts.CountAsync(j => j.Type == JobType.Internship);
            ViewBag.CompanyCount = await _context.CompanyProfiles.CountAsync();

            // The 6 newest open posts
            var latest = await openPosts
                .Include(j => j.CompanyProfile)
                .OrderByDescending(j => j.PostedAt)
                .Take(6)
                .ToListAsync();

            return View(latest);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
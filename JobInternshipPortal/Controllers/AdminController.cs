using JobInternshipPortal.Data;
using JobInternshipPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobInternshipPortal.Controllers
{
    // Only the Admin can open these pages
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ===== Dashboard =====

        // GET: /Admin
        public async Task<IActionResult> Index()
        {
            ViewBag.StudentCount = (await _userManager.GetUsersInRoleAsync("Student")).Count;
            ViewBag.CompanyCount = (await _userManager.GetUsersInRoleAsync("Company")).Count;
            ViewBag.OpenPostCount = await _context.JobPosts
                .CountAsync(j => j.IsActive && j.Deadline >= DateTime.Today);
            ViewBag.ApplicationCount = await _context.JobApplications.CountAsync();

            // Number of applicants for each post
            ViewBag.ApplicantCounts = await _context.JobApplications
                .GroupBy(a => a.JobPostId)
                .ToDictionaryAsync(g => g.Key, g => g.Count());

            // All posts, newest first
            var posts = await _context.JobPosts
                .Include(j => j.CompanyProfile)
                .OrderByDescending(j => j.PostedAt)
                .ToListAsync();

            return View(posts);
        }

        // POST: /Admin/DeletePost/5  (remove any post)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePost(int id)
        {
            var post = await _context.JobPosts.FindAsync(id);
            if (post == null) return NotFound();

            _context.JobPosts.Remove(post);
            await _context.SaveChangesAsync();

            TempData["Message"] = $"The post \"{post.Title}\" was removed.";
            return RedirectToAction(nameof(Index));
        }

        // ===== Categories =====

        // GET: /Admin/Categories
        public async Task<IActionResult> Categories()
        {
            var categories = await _context.Categories.OrderBy(c => c.Name).ToListAsync();

            // How many posts use each category
            ViewBag.PostCounts = await _context.JobPosts
                .GroupBy(j => j.CategoryId)
                .ToDictionaryAsync(g => g.Key, g => g.Count());

            return View(categories);
        }

        // POST: /Admin/AddCategory
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCategory(string name)
        {
            name = (name ?? string.Empty).Trim();

            if (name.Length == 0 || name.Length > 100)
            {
                TempData["Error"] = "Please enter a category name (up to 100 characters).";
            }
            else if (await _context.Categories.AnyAsync(c => c.Name == name))
            {
                TempData["Error"] = $"The category \"{name}\" already exists.";
            }
            else
            {
                _context.Categories.Add(new Category { Name = name });
                await _context.SaveChangesAsync();
                TempData["Message"] = $"Category \"{name}\" added.";
            }

            return RedirectToAction(nameof(Categories));
        }

        // POST: /Admin/DeleteCategory/5  (only if no post uses it)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();

            if (await _context.JobPosts.AnyAsync(j => j.CategoryId == id))
            {
                TempData["Error"] = $"\"{category.Name}\" is used by job posts, so it cannot be deleted.";
                return RedirectToAction(nameof(Categories));
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            TempData["Message"] = $"Category \"{category.Name}\" deleted.";
            return RedirectToAction(nameof(Categories));
        }

        // ===== Users =====

        // GET: /Admin/Users  (all accounts with their role)
        public async Task<IActionResult> Users()
        {
            var rows = new List<(string Email, string Role)>();

            foreach (var role in new[] { "Admin", "Company", "Student" })
            {
                var users = await _userManager.GetUsersInRoleAsync(role);
                rows.AddRange(users.Select(u => (u.Email ?? "", role)));
            }

            return View(rows.OrderBy(r => r.Role).ThenBy(r => r.Email).ToList());
        }
    }
}
using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    [Authorize(Roles = AppRoles.Admin)]
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Categories
        public async Task<IActionResult> Index()
        {
            // Include(c => c.Listings) also loads the listings so we can show how many each category has
            var categories = await _context.Categories
                .Include(c => c.Listings)
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(categories);
        }

        // GET: /Categories/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name")] Category category)
        {
            category.Name = category.Name?.Trim() ?? string.Empty;

            if (await CategoryNameExistsAsync(category.Name))
            {
                ModelState.AddModelError("Name", "A category with this name already exists.");
            }

            if (ModelState.IsValid)
            {
                _context.Categories.Add(category);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Category '{category.Name}' was created successfully.";
                return RedirectToAction(nameof(Index));
            }

            return View(category);
        }

        // GET: /Categories/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();

            return View(category);
        }

        // POST: /Categories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name")] Category category)
        {
            if (id != category.Id) return NotFound();

            category.Name = category.Name?.Trim() ?? string.Empty;

            // The current category is excluded, otherwise it would conflict with its own name
            if (await CategoryNameExistsAsync(category.Name, category.Id))
            {
                ModelState.AddModelError("Name", "A category with this name already exists.");
            }

            if (ModelState.IsValid)
            {
                var existingCategory = await _context.Categories.FindAsync(id);
                if (existingCategory == null) return NotFound();

                existingCategory.Name = category.Name;
                await _context.SaveChangesAsync();

                TempData["Success"] = $"Category '{existingCategory.Name}' was updated successfully.";
                return RedirectToAction(nameof(Index));
            }

            return View(category);
        }

        // GET: /Categories/Delete/5 (confirmation page only, nothing is deleted here)
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var category = await _context.Categories
                .Include(c => c.Listings)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null) return NotFound();

            return View(category);
        }

        // POST: /Categories/Delete/5
        // [ActionName("Delete")] keeps the URL as "Delete" while the C# method needs a different name,
        // because it would otherwise have the same signature as the GET method above.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Listings)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category != null)
            {
                int deletedListingsCount = category.Listings.Count;
                string categoryName = category.Name;

                // Cascade delete (configured in ApplicationDbContext) removes the category and all its listings
                _context.Categories.Remove(category);
                await _context.SaveChangesAsync();

                TempData["Success"] = deletedListingsCount > 0
                    ? $"Category '{categoryName}' and {deletedListingsCount} associated listing(s) were deleted."
                    : $"Category '{categoryName}' was deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }

        // Category names must be unique. SQL Server comparison is case-insensitive by default.
        private Task<bool> CategoryNameExistsAsync(string name, int? excludeId = null)
        {
            if (string.IsNullOrEmpty(name)) return Task.FromResult(false);

            return _context.Categories.AnyAsync(c => c.Name == name && c.Id != excludeId);
        }
    }
}
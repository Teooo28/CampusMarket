using CampusMarket.Data;
using CampusMarket.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    [Authorize(Roles = "Admin")]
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
            // Include(c => c.Listings) aduce și anunțurile ca să putem afișa câte sunt în fiecare categorie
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

            // Check 3: Validare nume unic (case-insensitive)
            if (!string.IsNullOrEmpty(category.Name))
            {
                bool alreadyExists = await _context.Categories
                    .AnyAsync(c => c.Name.ToLower() == category.Name.ToLower());

                if (alreadyExists)
                {
                    ModelState.AddModelError("Name", "A category with this name already exists.");
                }
            }

            if (ModelState.IsValid)
            {
                _context.Categories.Add(category);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Category '{category.Name}' was created successfully.";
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

            // Check 3: Validare nume unic, excluzând categoria curentă (c.Id != category.Id)
            if (!string.IsNullOrEmpty(category.Name))
            {
                bool alreadyExists = await _context.Categories
                    .AnyAsync(c => c.Id != category.Id && c.Name.ToLower() == category.Name.ToLower());

                if (alreadyExists)
                {
                    ModelState.AddModelError("Name", "A category with this name already exists.");
                }
            }

            if (ModelState.IsValid)
            {
                var existingCategory = await _context.Categories.FindAsync(id);
                if (existingCategory == null) return NotFound();

                existingCategory.Name = category.Name;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Category '{existingCategory.Name}' was updated successfully.";
                return RedirectToAction(nameof(Index));
            }

            return View(category);
        }

        // GET: /Categories/Delete/5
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

                // Check 4: Cascade Delete șterge automat categoria + toate anunțurile asociate
                _context.Categories.Remove(category);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = deletedListingsCount > 0
                    ? $"Category '{categoryName}' and {deletedListingsCount} associated listing(s) were deleted."
                    : $"Category '{categoryName}' was deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
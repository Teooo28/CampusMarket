using System.Diagnostics;
using CampusMarket.Data;
using CampusMarket.Models;
using CampusMarket.Models.Enums;
using CampusMarket.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private const int PageSize = 6;
        private const int MaxSearchLength = 100;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? categoryId, string? searchTerm, ProductCondition? condition, CatalogSortOrder? sortBy, int page = 1)
        {
            if (page < 1) page = 1;

            var query = _context.Listings
                .Include(l => l.Category)
                .Where(l => l.Status == ListingStatus.Approved);

            string? selectedCategoryName = null;
            if (categoryId.HasValue)
            {
                query = query.Where(l => l.CategoryId == categoryId.Value);
                selectedCategoryName = await _context.Categories
                    .Where(c => c.Id == categoryId.Value)
                    .Select(c => c.Name)
                    .FirstOrDefaultAsync();
            }

            // Trim spaces and cap the length so a huge text never reaches the database
            var trimmedSearch = searchTerm?.Trim();
            if (trimmedSearch != null && trimmedSearch.Length > MaxSearchLength)
            {
                trimmedSearch = trimmedSearch.Substring(0, MaxSearchLength);
            }

            if (!string.IsNullOrWhiteSpace(trimmedSearch))
            {
                query = query.Where(l => l.Title.Contains(trimmedSearch));
            }

            if (condition.HasValue)
            {
                query = query.Where(l => l.Condition == condition.Value);
            }

            var totalItems = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
            if (page > totalPages) page = totalPages;

            // Equal prices (or dates) are broken by CreatedAt and Id, so listings never jump between pages
            IOrderedQueryable<Listing> orderedQuery = sortBy switch
            {
                CatalogSortOrder.PriceAsc => query.OrderBy(l => l.Price).ThenByDescending(l => l.CreatedAt).ThenBy(l => l.Id),
                CatalogSortOrder.PriceDesc => query.OrderByDescending(l => l.Price).ThenByDescending(l => l.CreatedAt).ThenBy(l => l.Id),
                _ => query.OrderByDescending(l => l.CreatedAt).ThenBy(l => l.Id)
            };

            var listings = await orderedQuery
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            var viewModel = new ProductCatalogViewModel
            {
                Listings = listings,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalItems = totalItems,
                CategoryId = categoryId,
                SelectedCategoryName = selectedCategoryName,
                SearchTerm = trimmedSearch,
                Condition = condition,
                SortBy = sortBy
            };

            return View(viewModel);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public IActionResult AddToCart(int listingId)
        {
            TempData["Success"] = "Shopping cart functionality will be available in the next sprint.";
            return RedirectToAction(nameof(Index));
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
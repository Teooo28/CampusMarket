using System.Security.Claims;
using CampusMarket.Data;
using CampusMarket.Models;
using CampusMarket.Models.Enums;
using CampusMarket.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;

namespace CampusMarket.Controllers
{
    [Authorize(Roles = AppRoles.Seller)]
    public class ListingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

        public ListingsController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // GET: /Listings/MyListings
        public async Task<IActionResult> MyListings()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var listings = await _context.Listings
                .Include(l => l.Category)
                .Where(l => l.SellerId == userId)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync();

            return View(listings);
        }

        // GET: /Listings/Create
        public async Task<IActionResult> Create()
        {
            var viewModel = new ListingCreateViewModel
            {
                Categories = await GetCategoriesSelectListAsync()
            };

            return View(viewModel);
        }

        // POST: /Listings/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ListingCreateViewModel model)
        {
            if (model.ImageFile != null)
            {
                ValidateImageFile(model.ImageFile, nameof(model.ImageFile));
            }

            if (!ModelState.IsValid)
            {
                model.Categories = await GetCategoriesSelectListAsync();
                return View(model);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var imagePath = await SaveAndResizeImageAsync(model.ImageFile!);

            var listing = new Listing
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                Price = model.Price!.Value,
                Stock = model.Stock!.Value,
                Condition = model.Condition!.Value,
                CategoryId = model.CategoryId!.Value,
                ImagePath = imagePath,
                SellerId = userId,
                Status = ListingStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _context.Listings.Add(listing);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Your listing has been submitted and is pending admin approval.";
            return RedirectToAction(nameof(MyListings));
        }

        // GET: /Listings/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var listing = await _context.Listings.FirstOrDefaultAsync(l => l.Id == id);

            if (listing == null) return NotFound();
            if (listing.SellerId != userId) return Forbid();

            var viewModel = new ListingEditViewModel
            {
                Id = listing.Id,
                Title = listing.Title,
                Description = listing.Description,
                Price = listing.Price,
                Stock = listing.Stock,
                Condition = listing.Condition,
                CategoryId = listing.CategoryId,
                ExistingImagePath = listing.ImagePath,
                Categories = await GetCategoriesSelectListAsync()
            };

            return View(viewModel);
        }

        // POST: /Listings/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ListingEditViewModel model)
        {
            if (id != model.Id) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var listing = await _context.Listings.FirstOrDefaultAsync(l => l.Id == id);

            if (listing == null) return NotFound();
            if (listing.SellerId != userId) return Forbid();

            if (model.NewImageFile != null)
            {
                ValidateImageFile(model.NewImageFile, nameof(model.NewImageFile));
            }

            if (!ModelState.IsValid)
            {
                model.ExistingImagePath = listing.ImagePath;
                model.Categories = await GetCategoriesSelectListAsync();
                return View(model);
            }

            if (model.NewImageFile != null)
            {
                DeleteLocalImage(listing.ImagePath);
                listing.ImagePath = await SaveAndResizeImageAsync(model.NewImageFile);
            }

            listing.Title = model.Title.Trim();
            listing.Description = model.Description.Trim();
            listing.Price = model.Price!.Value;
            listing.Stock = model.Stock!.Value;
            listing.Condition = model.Condition!.Value;
            listing.CategoryId = model.CategoryId!.Value;
            listing.Status = ListingStatus.Pending;
            listing.AdminFeedback = null;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Your listing was updated and sent back to Pending for admin approval.";
            return RedirectToAction(nameof(MyListings));
        }

        // GET: /Listings/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var listing = await _context.Listings
                .Include(l => l.Category)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (listing == null) return NotFound();
            if (listing.SellerId != userId) return Forbid();

            return View(listing);
        }

        // POST: /Listings/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var listing = await _context.Listings.FirstOrDefaultAsync(l => l.Id == id);

            if (listing == null) return NotFound();
            if (listing.SellerId != userId) return Forbid();

            DeleteLocalImage(listing.ImagePath);
            _context.Listings.Remove(listing);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Your listing has been deleted.";
            return RedirectToAction(nameof(MyListings));
        }

        private async Task<List<SelectListItem>> GetCategoriesSelectListAsync()
        {
            return await _context.Categories
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name
                })
                .ToListAsync();
        }

        private void ValidateImageFile(IFormFile file, string fieldName)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                ModelState.AddModelError(fieldName, "Only .jpg, .jpeg, .png, and .webp image files are allowed.");
            }

            if (file.Length > MaxFileSizeBytes)
            {
                ModelState.AddModelError(fieldName, "Image size cannot exceed 5 MB.");
            }
        }

        private async Task<string> SaveAndResizeImageAsync(IFormFile file)
        {
            var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads");
            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid()}.jpg";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using var stream = file.OpenReadStream();
            using var image = await Image.LoadAsync(stream);

            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Size = new Size(800, 600),
                Mode = ResizeMode.Crop
            }));

            await image.SaveAsJpegAsync(filePath);

            return $"/uploads/{fileName}";
        }

        private void DeleteLocalImage(string? imagePath)
        {
            if (string.IsNullOrEmpty(imagePath)) return;

            var fullPath = Path.Combine(_environment.WebRootPath, imagePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }
    }
}
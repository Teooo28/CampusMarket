using System.Security.Claims;
using CampusMarket.Data;
using CampusMarket.Models;
using CampusMarket.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    [Authorize]
    public class FavoritesController : Controller
    {
        private const int MaxQuantityPerItem = 100;
        private const string PendingFavoriteKey = "PendingFavoriteListingId";

        private readonly ApplicationDbContext _context;

        public FavoritesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Favorites
        public async Task<IActionResult> Index()
        {
            var userId = GetUserId();

            var favorites = await _context.Favorites
                .Include(f => f.Listing)
                    .ThenInclude(l => l!.Category)
                .Where(f => f.UserId == userId && f.Listing != null && f.Listing.Status == ListingStatus.Approved)
                .OrderByDescending(f => f.Id)
                .ToListAsync();

            return View(favorites);
        }

        // POST: /Favorites/Toggle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int listingId, string? returnUrl = null)
        {
            await ToggleFavoriteAsync(GetUserId(), listingId);
            return RedirectBack(returnUrl);
        }

        // POST: /Favorites/LoginToToggle
        // Redirects unauthenticated visitors to Login, then automatically saves the listing to Favorites.
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult LoginToToggle(int listingId, string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectBack(returnUrl);
            }

            TempData[PendingFavoriteKey] = listingId;

            var resumeUrl = Url.Action(nameof(Resume), "Favorites", new { returnUrl });
            return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = resumeUrl });
        }

        // GET: /Favorites/Resume
        public async Task<IActionResult> Resume(string? returnUrl = null)
        {
            if (TempData[PendingFavoriteKey] is int listingId)
            {
                await ToggleFavoriteAsync(GetUserId(), listingId, addOnly: true);
            }

            return RedirectBack(returnUrl);
        }

        // POST: /Favorites/MoveToCart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveToCart(int listingId)
        {
            var userId = GetUserId();

            var favorite = await _context.Favorites
                .Include(f => f.Listing)
                .FirstOrDefaultAsync(f => f.UserId == userId && f.ListingId == listingId);

            if (favorite == null || favorite.Listing == null || favorite.Listing.Status != ListingStatus.Approved)
            {
                TempData["Error"] = "This listing is no longer available.";
                return RedirectToAction(nameof(Index));
            }

            var listing = favorite.Listing;

            if (listing.SellerId == userId)
            {
                TempData["Error"] = "You cannot add your own listing to the cart.";
                return RedirectToAction(nameof(Index));
            }

            if (listing.Stock <= 0)
            {
                TempData["Error"] = $"'{listing.Title}' is out of stock.";
                return RedirectToAction(nameof(Index));
            }

            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.UserId == userId && ci.ListingId == listingId);

            var newQuantity = (cartItem?.Quantity ?? 0) + 1;
            var maxQuantity = Math.Min(listing.Stock, MaxQuantityPerItem);

            if (newQuantity > maxQuantity)
            {
                TempData["Error"] = $"You can have at most {maxQuantity} of '{listing.Title}' in your cart.";
                return RedirectToAction(nameof(Index));
            }

            if (cartItem == null)
            {
                _context.CartItems.Add(new CartItem
                {
                    UserId = userId,
                    ListingId = listingId,
                    Quantity = 1
                });
            }
            else
            {
                cartItem.Quantity = newQuantity;
            }

            _context.Favorites.Remove(favorite);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Could not move the item to the cart. Please try again.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = $"'{listing.Title}' was moved to your cart.";
            return RedirectToAction(nameof(Index));
        }

        private async Task ToggleFavoriteAsync(string userId, int listingId, bool addOnly = false)
        {
            var existing = await _context.Favorites
                .FirstOrDefaultAsync(f => f.UserId == userId && f.ListingId == listingId);

            if (existing != null)
            {
                if (!addOnly)
                {
                    _context.Favorites.Remove(existing);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Removed from your favorites.";
                }
                return;
            }

            var listingExists = await _context.Listings
                .AnyAsync(l => l.Id == listingId && l.Status == ListingStatus.Approved);

            if (!listingExists)
            {
                TempData["Error"] = "This listing is no longer available.";
                return;
            }

            _context.Favorites.Add(new Favorite
            {
                UserId = userId,
                ListingId = listingId
            });

            try
            {
                await _context.SaveChangesAsync();
                TempData["Success"] = "Added to your favorites.";
            }
            catch (DbUpdateException)
            {
                // Protected by the unique index (UserId, ListingId) against duplicate entries
                TempData["Error"] = "This listing is already in your favorites.";
            }
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        }

        private IActionResult RedirectBack(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }
    }
}

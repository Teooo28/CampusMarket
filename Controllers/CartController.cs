using System.Security.Claims;
using CampusMarket.Data;
using CampusMarket.Models;
using CampusMarket.Models.Enums;
using CampusMarket.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private const int MaxQuantityPerItem = 100;
        private const string PendingListingKey = "PendingCartListingId";

        private readonly ApplicationDbContext _context;

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Cart
        public async Task<IActionResult> Index()
        {
            var userId = GetUserId();

            var items = await _context.CartItems
                .Include(ci => ci.Listing)
                .Where(ci => ci.UserId == userId)
                .OrderBy(ci => ci.Id)
                .ToListAsync();

            return View(new CartViewModel { Items = items });
        }

        // POST: /Cart/Add
        // Also used by the catalog and the details page. returnUrl brings the user back to the page they came from.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int listingId, int quantity = 1, string? returnUrl = null)
        {
            await TryAddToCartAsync(GetUserId(), listingId, quantity);
            return RedirectBack(returnUrl);
        }

        // POST: /Cart/LoginToAdd
        // A visitor who is not logged in presses "Log in to add to cart". We remember which listing they wanted,
        // send them to the login page and, after logging in, they arrive at Resume.
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult LoginToAdd(int listingId, string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectBack(returnUrl);
            }

            TempData[PendingListingKey] = listingId;

            var resumeUrl = Url.Action(nameof(Resume), "Cart", new { returnUrl });
            return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = resumeUrl });
        }

        // GET: /Cart/Resume
        // The address the visitor returns to after logging in. Reading the value from TempData removes it,
        // so the listing is added only once. Nothing is added unless the visitor pressed the button before
        // (the value exists only after the POST above), so a link someone sends cannot add things to a cart.
        public async Task<IActionResult> Resume(string? returnUrl = null)
        {
            if (TempData[PendingListingKey] is int listingId)
            {
                await TryAddToCartAsync(GetUserId(), listingId, 1);
            }

            return RedirectBack(returnUrl);
        }

        // POST: /Cart/UpdateQuantity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int id, int quantity)
        {
            var userId = GetUserId();

            // Looking the item up by id AND user id makes sure nobody can change another user's cart
            var cartItem = await _context.CartItems
                .Include(ci => ci.Listing)
                .FirstOrDefaultAsync(ci => ci.Id == id && ci.UserId == userId);

            if (cartItem == null || cartItem.Listing == null)
            {
                return NotFound();
            }

            var maxQuantity = Math.Min(cartItem.Listing.Stock, MaxQuantityPerItem);

            if (quantity < 1)
            {
                TempData["Error"] = "Quantity must be at least 1. Use Remove to delete the item.";
            }
            else if (maxQuantity < 1)
            {
                TempData["Error"] = $"'{cartItem.Listing.Title}' is out of stock.";
            }
            else if (quantity > maxQuantity)
            {
                TempData["Error"] = $"Only {maxQuantity} of '{cartItem.Listing.Title}' are available.";
            }
            else
            {
                cartItem.Quantity = quantity;
                await _context.SaveChangesAsync();
                TempData["Success"] = "Quantity updated.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id)
        {
            var userId = GetUserId();

            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.Id == id && ci.UserId == userId);

            if (cartItem == null)
            {
                return NotFound();
            }

            _context.CartItems.Remove(cartItem);
            await _context.SaveChangesAsync();

            TempData["Success"] = "The item was removed from your cart.";
            return RedirectToAction(nameof(Index));
        }

        // Adds the listing to the cart (or increases its quantity). The result is passed to the next page
        // through TempData: "CartAdded..." keys open the "added to cart" window, "Error" shows a red message.
        private async Task<bool> TryAddToCartAsync(string userId, int listingId, int quantity)
        {
            var listing = await _context.Listings
                .FirstOrDefaultAsync(l => l.Id == listingId && l.Status == ListingStatus.Approved);

            if (listing == null)
            {
                TempData["Error"] = "This listing is no longer available.";
                return false;
            }

            // A seller cannot buy from himself
            if (listing.SellerId == userId)
            {
                TempData["Error"] = "You cannot add your own listing to the cart.";
                return false;
            }

            if (quantity < 1)
            {
                TempData["Error"] = "Quantity must be at least 1.";
                return false;
            }

            if (listing.Stock <= 0)
            {
                TempData["Error"] = $"'{listing.Title}' is out of stock.";
                return false;
            }

            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.UserId == userId && ci.ListingId == listingId);

            var newQuantity = (cartItem?.Quantity ?? 0) + quantity;
            var maxQuantity = Math.Min(listing.Stock, MaxQuantityPerItem);

            if (newQuantity > maxQuantity)
            {
                TempData["Error"] = $"You can have at most {maxQuantity} of '{listing.Title}' in your cart.";
                return false;
            }

            if (cartItem == null)
            {
                _context.CartItems.Add(new CartItem
                {
                    UserId = userId,
                    ListingId = listingId,
                    Quantity = quantity
                });
            }
            else
            {
                cartItem.Quantity = newQuantity;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Happens if the same item is added twice at the same moment (unique index on user + listing)
                TempData["Error"] = "The item could not be added to the cart. Please try again.";
                return false;
            }

            TempData["CartAddedTitle"] = listing.Title;
            TempData["CartAddedImage"] = listing.ImagePath;
            return true;
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        }

        // Only local addresses are accepted, so the returnUrl cannot send the user to another website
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

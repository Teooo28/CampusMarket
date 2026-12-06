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
    public class ReservationsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReservationsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Reservations
        // "My Reservations": the reservations of the logged-in user, newest first
        public async Task<IActionResult> Index()
        {
            var userId = GetUserId();

            var reservations = await _context.Reservations
                .Include(r => r.Listing)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.ReservedAt)
                .ToListAsync();

            return View(reservations);
        }

        // POST: /Reservations/Create
        // Turns the whole cart into reservations. It is all or nothing: if one item cannot be reserved,
        // the transaction is rolled back and nothing changes (no stock lost, cart untouched).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create()
        {
            var userId = GetUserId();

            var cartItems = await _context.CartItems
                .Include(ci => ci.Listing)
                .Where(ci => ci.UserId == userId)
                .ToListAsync();

            if (!cartItems.Any())
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            // A transaction groups several database changes: they are all saved together (Commit) or all cancelled (Rollback)
            await using var transaction = await _context.Database.BeginTransactionAsync();
            string? problem = null;

            foreach (var item in cartItems)
            {
                var listing = item.Listing;

                if (listing == null || listing.Status != ListingStatus.Approved)
                {
                    problem = "A listing in your cart is no longer available.";
                    break;
                }

                var quantity = item.Quantity;

                // One SQL statement: "decrease Stock only if there is enough". The check and the decrease happen
                // together, so two people reserving the last item at the same moment cannot both succeed.
                var updatedRows = await _context.Listings
                    .Where(l => l.Id == listing.Id && l.Status == ListingStatus.Approved && l.Stock >= quantity)
                    .ExecuteUpdateAsync(s => s.SetProperty(l => l.Stock, l => l.Stock - quantity));

                if (updatedRows == 0)
                {
                    problem = $"Not enough stock for '{listing.Title}'. Please adjust your cart.";
                    break;
                }

                _context.Reservations.Add(new Reservation
                {
                    UserId = userId,
                    ListingId = listing.Id,
                    Quantity = quantity,
                    TotalPrice = listing.Price * quantity,
                    ReservedAt = DateTime.UtcNow
                });
            }

            if (problem != null)
            {
                await transaction.RollbackAsync();
                TempData["Error"] = problem;
                return RedirectToAction("Index", "Cart");
            }

            _context.CartItems.RemoveRange(cartItems);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["Success"] = "Your reservation was placed.";
            return RedirectToAction(nameof(Index));
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        }
    }
}

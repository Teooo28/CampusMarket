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

        // GET: /Reservations/Received
        // The reservations made on the listings of the logged-in seller: pending ones first
        [Authorize(Roles = AppRoles.Seller)]
        public async Task<IActionResult> Received()
        {
            var userId = GetUserId();

            var reservations = await _context.Reservations
                .Include(r => r.Listing)
                .Include(r => r.User)
                .Where(r => r.Listing!.SellerId == userId)
                .OrderBy(r => r.Status)
                .ThenByDescending(r => r.ReservedAt)
                .ToListAsync();

            return View(reservations);
        }

        // POST: /Reservations/Confirm
        // The seller confirms a pending reservation
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Seller)]
        public async Task<IActionResult> Confirm(int id)
        {
            var reservation = await _context.Reservations
                .Include(r => r.Listing)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reservation == null)
            {
                return NotFound();
            }

            // Only the seller of the reserved listing can confirm
            if (reservation.Listing?.SellerId != GetUserId())
            {
                return Forbid();
            }

            // The status is changed only if it is still Pending, so two clicks at the same time cannot clash
            var changed = await _context.Reservations
                .Where(r => r.Id == id && r.Status == ReservationStatus.Pending)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, ReservationStatus.Confirmed));

            if (changed == 0)
            {
                TempData["Error"] = "This reservation was already changed.";
            }
            else
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = reservation.UserId,
                    Message = Notification.Fit($"Your reservation for '{reservation.Listing!.Title}' was confirmed by the seller."),
                    LinkUrl = Url.Action(nameof(Index), "Reservations")
                });
                await _context.SaveChangesAsync();

                TempData["Success"] = "Reservation confirmed.";
            }

            return RedirectToAction(nameof(Received));
        }

        // POST: /Reservations/Cancel
        // The buyer can cancel a Pending reservation; the seller can cancel a Pending or Confirmed one.
        // The reserved quantity goes back to the listing stock.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = GetUserId();

            var reservation = await _context.Reservations
                .Include(r => r.Listing)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reservation == null)
            {
                return NotFound();
            }

            var isSeller = reservation.Listing?.SellerId == userId;
            var isBuyer = reservation.UserId == userId;

            if (!isSeller && !isBuyer)
            {
                return Forbid();
            }

            var redirectTo = isSeller ? nameof(Received) : nameof(Index);

            await using var transaction = await _context.Database.BeginTransactionAsync();

            // Change the status only if it is still allowed to be cancelled (checked in the database, at the same moment)
            var changed = await _context.Reservations
                .Where(r => r.Id == id
                    && (r.Status == ReservationStatus.Pending
                        || (isSeller && r.Status == ReservationStatus.Confirmed)))
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, ReservationStatus.Cancelled));

            if (changed == 0)
            {
                await transaction.RollbackAsync();
                TempData["Error"] = "This reservation can no longer be cancelled.";
                return RedirectToAction(redirectTo);
            }

            // Give the quantity back to the listing
            var quantity = reservation.Quantity;
            var listingId = reservation.ListingId;
            await _context.Listings
                .Where(l => l.Id == listingId)
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.Stock, l => l.Stock + quantity));

            // Tell the other side: the buyer if the seller cancelled, the seller if the buyer cancelled
            var title = reservation.Listing!.Title;
            _context.Notifications.Add(isSeller
                ? new Notification
                {
                    UserId = reservation.UserId,
                    Message = Notification.Fit($"Your reservation for '{title}' was cancelled by the seller."),
                    LinkUrl = Url.Action(nameof(Index), "Reservations")
                }
                : new Notification
                {
                    UserId = reservation.Listing.SellerId,
                    Message = Notification.Fit($"A reservation for your listing '{title}' was cancelled by the buyer."),
                    LinkUrl = Url.Action(nameof(Received), "Reservations")
                });
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["Success"] = "Reservation cancelled.";
            return RedirectToAction(redirectTo);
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

                if (listing.SellerId == userId)
                {
                    problem = $"You cannot reserve your own listing '{listing.Title}'. Remove it from your cart.";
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

                // The seller finds out about the new reservation (saved together with it, in the same transaction)
                _context.Notifications.Add(new Notification
                {
                    UserId = listing.SellerId,
                    Message = Notification.Fit($"New reservation: {quantity} x '{listing.Title}'. Confirm or cancel it."),
                    LinkUrl = Url.Action(nameof(Received), "Reservations")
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

using CampusMarket.Data;
using CampusMarket.Models;
using CampusMarket.Models.Enums;
using CampusMarket.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    [Authorize(Roles = AppRoles.Admin)]
    public class AdminListingsController : Controller
    {
        private const int MaxFeedbackLength = 500;

        private readonly ApplicationDbContext _context;

        public AdminListingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /AdminListings?status=Pending
        public async Task<IActionResult> Index(ListingStatus status = ListingStatus.Pending)
        {
            var query = _context.Listings
                .Include(l => l.Category)
                .Include(l => l.Seller)
                .Where(l => l.Status == status);

            // Pending: oldest first (first come, first reviewed). Other tabs: newest first.
            query = status == ListingStatus.Pending
                ? query.OrderBy(l => l.CreatedAt)
                : query.OrderByDescending(l => l.CreatedAt);

            var model = new AdminListingsIndexViewModel
            {
                CurrentStatus = status,
                Listings = await query.ToListAsync(),
                PendingCount = await _context.Listings.CountAsync(l => l.Status == ListingStatus.Pending),
                RejectedCount = await _context.Listings.CountAsync(l => l.Status == ListingStatus.Rejected),
                ApprovedCount = await _context.Listings.CountAsync(l => l.Status == ListingStatus.Approved)
            };

            return View(model);
        }

        // POST: /AdminListings/Approve/5
        // "filter" is the tab the admin was looking at, so we can return to it
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, ListingStatus filter = ListingStatus.Pending)
        {
            var listing = await _context.Listings.FindAsync(id);
            if (listing == null)
            {
                return NotFound();
            }

            listing.Status = ListingStatus.Approved;
            listing.AdminFeedback = null; // an approved listing has no rejection reason

            _context.Notifications.Add(new Notification
            {
                UserId = listing.SellerId,
                Message = $"Your listing '{listing.Title}' was approved and is now live!",
                LinkUrl = Url.Action("Details", "Listings", new { id = listing.Id })
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Listing '{listing.Title}' was approved and is now public.";
            return RedirectToAction(nameof(Index), new { status = filter });
        }

        // POST: /AdminListings/Reject/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string? reason, ListingStatus filter = ListingStatus.Pending)
        {
            var listing = await _context.Listings.FindAsync(id);
            if (listing == null)
            {
                return NotFound();
            }

            reason = reason?.Trim();

            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Please write a reason for rejecting the listing, so the seller knows what to fix.";
                return RedirectToAction(nameof(Index), new { status = filter });
            }

            if (reason.Length > MaxFeedbackLength)
            {
                TempData["Error"] = $"The rejection reason can have at most {MaxFeedbackLength} characters.";
                return RedirectToAction(nameof(Index), new { status = filter });
            }

            listing.Status = ListingStatus.Rejected;
            listing.AdminFeedback = reason;

            _context.Notifications.Add(new Notification
            {
                UserId = listing.SellerId,
                // The title and the reason can be long, so the text is cut to fit the 300 characters of a notification
                Message = Notification.Fit($"Your listing '{listing.Title}' was rejected. Reason: {reason}"),
                LinkUrl = Url.Action("Details", "Listings", new { id = listing.Id })
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Listing '{listing.Title}' was rejected. The seller can see your feedback.";
            return RedirectToAction(nameof(Index), new { status = filter });
        }
    }
}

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
    public class ReviewsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReviewsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST: /Reviews/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int listingId, int? rating, string? comment)
        {
            var listing = await _context.Listings
                .FirstOrDefaultAsync(l => l.Id == listingId && l.Status == ListingStatus.Approved);

            if (listing == null)
            {
                return NotFound();
            }

            var userId = GetUserId();

            // A seller cannot rate his own listing (he could raise his own average)
            if (listing.SellerId == userId)
            {
                TempData["Error"] = "You cannot review your own listing.";
                return RedirectToAction("Details", "Listings", new { id = listingId });
            }

            var alreadyReviewed = await _context.Reviews
                .AnyAsync(r => r.ListingId == listingId && r.UserId == userId);

            if (alreadyReviewed)
            {
                TempData["Error"] = "You have already reviewed this listing. You can edit your existing review.";
                return RedirectToAction("Details", "Listings", new { id = listingId });
            }

            var trimmedComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();

            if (!rating.HasValue && trimmedComment == null)
            {
                TempData["Error"] = "Please provide a star rating, a comment, or both.";
                return RedirectToAction("Details", "Listings", new { id = listingId });
            }

            if (rating.HasValue && (rating.Value < 1 || rating.Value > 5))
            {
                TempData["Error"] = "Rating must be between 1 and 5 stars.";
                return RedirectToAction("Details", "Listings", new { id = listingId });
            }

            if (trimmedComment != null && trimmedComment.Length > 1000)
            {
                TempData["Error"] = "Comment cannot exceed 1000 characters.";
                return RedirectToAction("Details", "Listings", new { id = listingId });
            }

            var review = new Review
            {
                ListingId = listingId,
                UserId = userId,
                Rating = rating,
                Comment = trimmedComment,
                CreatedAt = DateTime.UtcNow
            };

            _context.Reviews.Add(review);

            _context.Notifications.Add(new Notification
            {
                UserId = listing.SellerId,
                Message = Notification.Fit($"Someone left a new review on your listing '{listing.Title}'."),
                LinkUrl = Url.Action("Details", "Listings", new { id = listing.Id })
            });

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Two clicks at the same moment: the unique index (ListingId, UserId) refused the second review
                TempData["Error"] = "You have already reviewed this listing. You can edit your existing review.";
                return RedirectToAction("Details", "Listings", new { id = listingId });
            }

            await RecalculateAverageRatingAsync(listingId);

            TempData["Success"] = "Your review has been posted.";
            return RedirectToAction("Details", "Listings", new { id = listingId });
        }

        // POST: /Reviews/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, int? rating, string? comment)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null) return NotFound();

            if (review.UserId != GetUserId()) return Forbid();

            var listingId = review.ListingId;
            var trimmedComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();

            if (!rating.HasValue && trimmedComment == null)
            {
                TempData["Error"] = "Please provide a star rating, a comment, or both.";
                return RedirectToAction("Details", "Listings", new { id = listingId });
            }

            if (rating.HasValue && (rating.Value < 1 || rating.Value > 5))
            {
                TempData["Error"] = "Rating must be between 1 and 5 stars.";
                return RedirectToAction("Details", "Listings", new { id = listingId });
            }

            if (trimmedComment != null && trimmedComment.Length > 1000)
            {
                TempData["Error"] = "Comment cannot exceed 1000 characters.";
                return RedirectToAction("Details", "Listings", new { id = listingId });
            }

            review.Rating = rating;
            review.Comment = trimmedComment;
            await _context.SaveChangesAsync();

            await RecalculateAverageRatingAsync(listingId);

            TempData["Success"] = "Your review has been updated.";
            return RedirectToAction("Details", "Listings", new { id = listingId });
        }

        // POST: /Reviews/DeleteRating/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRating(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null) return NotFound();

            if (!CanModifyReview(review)) return Forbid();

            var listingId = review.ListingId;
            review.Rating = null;

            if (string.IsNullOrWhiteSpace(review.Comment))
            {
                _context.Reviews.Remove(review);
            }

            await _context.SaveChangesAsync();
            await RecalculateAverageRatingAsync(listingId);

            TempData["Success"] = "Rating removed and average score recalculated.";
            return RedirectToAction("Details", "Listings", new { id = listingId });
        }

        // POST: /Reviews/DeleteComment/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComment(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null) return NotFound();

            if (!CanModifyReview(review)) return Forbid();

            var listingId = review.ListingId;
            review.Comment = null;

            if (!review.Rating.HasValue)
            {
                _context.Reviews.Remove(review);
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Comment removed.";
            return RedirectToAction("Details", "Listings", new { id = listingId });
        }

        // POST: /Reviews/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null) return NotFound();

            if (!CanModifyReview(review)) return Forbid();

            var listingId = review.ListingId;
            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();

            await RecalculateAverageRatingAsync(listingId);

            TempData["Success"] = "Review deleted.";
            return RedirectToAction("Details", "Listings", new { id = listingId });
        }

        private async Task RecalculateAverageRatingAsync(int listingId)
        {
            var listing = await _context.Listings.FindAsync(listingId);
            if (listing == null) return;

            var ratings = await _context.Reviews
                .Where(r => r.ListingId == listingId && r.Rating.HasValue)
                .Select(r => r.Rating!.Value)
                .ToListAsync();

            listing.AverageRating = ratings.Count > 0
                ? Math.Round(ratings.Average(), 2)
                : 0.0;

            await _context.SaveChangesAsync();
        }

        private bool CanModifyReview(Review review)
        {
            return review.UserId == GetUserId() || User.IsInRole(AppRoles.Admin);
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        }
    }
}
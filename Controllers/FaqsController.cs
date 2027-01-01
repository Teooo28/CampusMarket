using System.Security.Claims;
using CampusMarket.Data;
using CampusMarket.Models;
using CampusMarket.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    [Authorize(Roles = AppRoles.Seller)]
    public class FaqsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public FaqsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Faqs/Manage?listingId=5
        public async Task<IActionResult> Manage(int listingId)
        {
            var listing = await _context.Listings
                .Include(l => l.Faqs)
                .FirstOrDefaultAsync(l => l.Id == listingId);

            if (listing == null) return NotFound();
            if (listing.SellerId != GetUserId()) return Forbid();

            var viewModel = new ManageFaqsViewModel
            {
                ListingId = listing.Id,
                ListingTitle = listing.Title,
                Faqs = listing.Faqs.OrderBy(f => f.Id).ToList()
            };

            return View(viewModel);
        }

        // POST: /Faqs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int listingId, [Bind(Prefix = "NewFaq")] FaqFormViewModel form)
        {
            var listing = await _context.Listings
                .Include(l => l.Faqs)
                .FirstOrDefaultAsync(l => l.Id == listingId);

            if (listing == null) return NotFound();
            if (listing.SellerId != GetUserId()) return Forbid();

            if (!ModelState.IsValid)
            {
                var viewModel = new ManageFaqsViewModel
                {
                    ListingId = listing.Id,
                    ListingTitle = listing.Title,
                    Faqs = listing.Faqs.OrderBy(f => f.Id).ToList(),
                    NewFaq = form
                };

                return View(nameof(Manage), viewModel);
            }

            var faq = new Faq
            {
                ListingId = listing.Id,
                Question = form.Question.Trim(),
                Answer = form.Answer.Trim()
            };

            _context.Faqs.Add(faq);
            await _context.SaveChangesAsync();

            TempData["Success"] = "FAQ added successfully.";
            return RedirectToAction(nameof(Manage), new { listingId = listing.Id });
        }

        // POST: /Faqs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string? question, string? answer)
        {
            var faq = await _context.Faqs
                .Include(f => f.Listing)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (faq == null || faq.Listing == null) return NotFound();
            if (faq.Listing.SellerId != GetUserId()) return Forbid();

            var listingId = faq.ListingId;
            var trimmedQuestion = question?.Trim() ?? string.Empty;
            var trimmedAnswer = answer?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(trimmedQuestion) || string.IsNullOrWhiteSpace(trimmedAnswer))
            {
                TempData["Error"] = "Both question and answer are required.";
                return RedirectToAction(nameof(Manage), new { listingId });
            }

            if (trimmedQuestion.Length > 300)
            {
                TempData["Error"] = "Question cannot exceed 300 characters.";
                return RedirectToAction(nameof(Manage), new { listingId });
            }

            if (trimmedAnswer.Length > 1000)
            {
                TempData["Error"] = "Answer cannot exceed 1000 characters.";
                return RedirectToAction(nameof(Manage), new { listingId });
            }

            faq.Question = trimmedQuestion;
            faq.Answer = trimmedAnswer;
            await _context.SaveChangesAsync();

            TempData["Success"] = "FAQ updated successfully.";
            return RedirectToAction(nameof(Manage), new { listingId });
        }

        // POST: /Faqs/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var faq = await _context.Faqs
                .Include(f => f.Listing)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (faq == null || faq.Listing == null) return NotFound();
            if (faq.Listing.SellerId != GetUserId()) return Forbid();

            var listingId = faq.ListingId;
            _context.Faqs.Remove(faq);
            await _context.SaveChangesAsync();

            TempData["Success"] = "FAQ deleted successfully.";
            return RedirectToAction(nameof(Manage), new { listingId });
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        }
    }
}
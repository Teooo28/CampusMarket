using CampusMarket.Data;
using CampusMarket.Models;
using CampusMarket.Models.Enums;
using CampusMarket.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    // Only logged-in users with the "User" role can access this controller.
    [Authorize(Roles = AppRoles.User)]
    public class SellerRequestsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SellerRequestsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Shows the current user's requests (newest first) and the request form.
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var requests = await _context.SellerRequests
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(requests);
        }

        // Creates a new Pending request, if the business rules allow it.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateSellerRequestViewModel model)
        {
            var userId = _userManager.GetUserId(User)!;

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "The reason is too long (max 500 characters).";
                return RedirectToAction(nameof(Index));
            }

            // Rule: a user who is already a seller cannot request the role again.
            if (User.IsInRole(AppRoles.Seller))
            {
                TempData["Error"] = "You are already a seller.";
                return RedirectToAction(nameof(Index));
            }

            // Rule: only one Pending request at a time (checked on the server, not only in the UI).
            bool hasPending = await _context.SellerRequests
                .AnyAsync(r => r.UserId == userId && r.Status == RequestStatus.Pending);

            if (hasPending)
            {
                TempData["Error"] = "You already have a request waiting for approval.";
                return RedirectToAction(nameof(Index));
            }

            _context.SellerRequests.Add(new SellerRequest
            {
                UserId = userId,
                Reason = model.Reason
            });
            await _context.SaveChangesAsync();

            TempData["Success"] = "Your request was sent to the administrator.";
            return RedirectToAction(nameof(Index));
        }
    }
}
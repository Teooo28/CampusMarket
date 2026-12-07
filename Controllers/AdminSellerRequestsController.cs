using CampusMarket.Data;
using CampusMarket.Models;
using CampusMarket.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    // Only administrators can review seller requests.
    [Authorize(Roles = AppRoles.Admin)]
    public class AdminSellerRequestsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminSellerRequestsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Lists all requests: Pending first (enum value 0), then the newest ones.
        public async Task<IActionResult> Index()
        {
            var requests = await _context.SellerRequests
                .Include(r => r.User)
                .OrderBy(r => r.Status)
                .ThenByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(requests);
        }

        // Approves a Pending request and gives the user the Seller role.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var request = await _context.SellerRequests
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null || request.User == null)
            {
                return NotFound();
            }

            // Rule: only Pending requests can be reviewed.
            if (request.Status != RequestStatus.Pending)
            {
                TempData["Error"] = "This request was already reviewed.";
                return RedirectToAction(nameof(Index));
            }

            // Assign the role first; the request is marked Approved only if this succeeds.
            if (!await _userManager.IsInRoleAsync(request.User, AppRoles.Seller))
            {
                var result = await _userManager.AddToRoleAsync(request.User, AppRoles.Seller);
                if (!result.Succeeded)
                {
                    TempData["Error"] = "Could not assign the Seller role.";
                    return RedirectToAction(nameof(Index));
                }
            }

            request.Status = RequestStatus.Approved;
            request.ReviewedAt = DateTime.UtcNow;

            _context.Notifications.Add(new Notification
            {
                UserId = request.UserId,
                // The Seller role reaches the login cookie only at the next login, so the user must log in again
                Message = "Congratulations! Your seller request was approved. Log out and log in again to start posting listings.",
                LinkUrl = Url.Action("Index", "Home")
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = $"{request.User.FullName} is now a seller.";
            return RedirectToAction(nameof(Index));
        }

        // Rejects a Pending request. The user's roles stay unchanged.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var request = await _context.SellerRequests.FirstOrDefaultAsync(r => r.Id == id);

            if (request == null)
            {
                return NotFound();
            }

            if (request.Status != RequestStatus.Pending)
            {
                TempData["Error"] = "This request was already reviewed.";
                return RedirectToAction(nameof(Index));
            }

            request.Status = RequestStatus.Rejected;
            request.ReviewedAt = DateTime.UtcNow;

            _context.Notifications.Add(new Notification
            {
                UserId = request.UserId,
                Message = "Your seller request was rejected by an administrator.",
                LinkUrl = Url.Action("Index", "Home")
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = "The request was rejected.";
            return RedirectToAction(nameof(Index));
        }
    }
}
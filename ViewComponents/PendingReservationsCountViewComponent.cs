using System.Security.Claims;
using CampusMarket.Data;
using CampusMarket.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.ViewComponents
{
    // Red badge with the number of Pending reservations made on the listings of the logged-in seller.
    // It is shown in two places of the user menu, so the number is computed only once per request.
    public class PendingReservationsCountViewComponent : ViewComponent
    {
        private const string CacheKey = "PendingReservationsCount";

        private readonly ApplicationDbContext _context;

        public PendingReservationsCountViewComponent(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // Only sellers receive reservations
            if (!UserClaimsPrincipal.IsInRole(AppRoles.Seller))
            {
                return View(0);
            }

            // Second call in the same request: reuse the number computed by the first one
            if (HttpContext.Items[CacheKey] is int cached)
            {
                return View(cached);
            }

            var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);

            var count = string.IsNullOrEmpty(userId)
                ? 0
                : await _context.Reservations
                    .CountAsync(r => r.Status == ReservationStatus.Pending && r.Listing!.SellerId == userId);

            HttpContext.Items[CacheKey] = count;
            return View(count);
        }
    }
}

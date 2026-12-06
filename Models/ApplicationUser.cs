using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        // The username shown in the navbar (not called Username: SQL Server column names ignore case, so it would clash with IdentityUser.UserName). Chosen by the user at registration; null for old accounts until they complete their profile.
        [StringLength(30)]
        public string? DisplayName { get; set; }

        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        // The phone number is stored in IdentityUser.PhoneNumber

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public ICollection<Listing> Listings { get; set; } = new List<Listing>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
        public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
        public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
        public ICollection<SellerRequest> SellerRequests { get; set; } = new List<SellerRequest>();
    }
}
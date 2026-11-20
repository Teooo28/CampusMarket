using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public class CartItem
    {
        public int Id { get; set; }

        [Required]
        [Range(1, 100, ErrorMessage = "Quantity must be at least 1.")]
        public int Quantity { get; set; } = 1;

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required]
        public int ListingId { get; set; }
        public Listing? Listing { get; set; }
    }
}
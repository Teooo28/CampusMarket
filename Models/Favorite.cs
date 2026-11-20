using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public class Favorite
    {
        public int Id { get; set; }

        public DateTime AddedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required]
        public int ListingId { get; set; }
        public Listing? Listing { get; set; }
    }
}
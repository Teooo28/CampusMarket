using System.ComponentModel.DataAnnotations;
using CampusMarket.Models.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models
{
    public class Reservation
    {
        public int Id { get; set; }

        [Required]
        [Range(1, 100)]
        public int Quantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }

        public DateTime ReservedAt { get; set; } = DateTime.UtcNow;

        // Pending when the buyer places it; the seller confirms it; either side can cancel (the stock goes back to the listing)
        public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required]
        public int ListingId { get; set; }
        public Listing? Listing { get; set; }
    }
}
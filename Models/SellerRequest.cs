using CampusMarket.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public class SellerRequest
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        public RequestStatus Status { get; set; } = RequestStatus.Pending;

        [StringLength(500)]
        public string? Reason { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReviewedAt { get; set; }
    }
}
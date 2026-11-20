using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models.ViewModels
{
    // Data submitted by the user when requesting the Seller role.
    public class CreateSellerRequestViewModel
    {
        [StringLength(500)]
        [Display(Name = "Why do you want to become a seller? (optional)")]
        public string? Reason { get; set; }
    }
}
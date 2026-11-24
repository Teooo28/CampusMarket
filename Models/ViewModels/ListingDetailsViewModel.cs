namespace CampusMarket.Models.ViewModels
{
    public class ListingDetailsViewModel
    {
        public Listing Listing { get; set; } = null!;
        public bool IsOwner { get; set; }
        public bool IsAdmin { get; set; }

        public bool CanSeeStatusAndFeedback => IsOwner || IsAdmin;
    }
}
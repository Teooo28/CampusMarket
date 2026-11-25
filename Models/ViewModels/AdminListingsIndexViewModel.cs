using CampusMarket.Models.Enums;

namespace CampusMarket.Models.ViewModels
{
    // Data for the admin page that lists listings by status (Pending / Rejected / Approved)
    public class AdminListingsIndexViewModel
    {
        public ListingStatus CurrentStatus { get; set; }

        public List<Listing> Listings { get; set; } = new List<Listing>();

        public int PendingCount { get; set; }

        public int RejectedCount { get; set; }

        public int ApprovedCount { get; set; }
    }
}

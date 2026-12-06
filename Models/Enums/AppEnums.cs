using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models.Enums
{
    public enum ProductCondition
    {
        New = 0,
        [Display(Name = "Like New")]
        LikeNew = 1,
        Used = 2
    }

    public enum ListingStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2
    }

    public enum ReservationStatus
    {
        Pending = 0,
        Confirmed = 1,
        Cancelled = 2
    }

    public enum RequestStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2
    }
}
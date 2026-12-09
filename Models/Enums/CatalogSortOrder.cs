using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models.Enums
{
    // Sort options of the catalog. The Display names are shown in the "Sort by" dropdown.
    public enum CatalogSortOrder
    {
        Newest = 0,
        [Display(Name = "Price: Low to High")]
        PriceAsc = 1,
        [Display(Name = "Price: High to Low")]
        PriceDesc = 2,
        [Display(Name = "Rating: High to Low")]
        RatingDesc = 3
    }
}

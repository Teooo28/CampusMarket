using CampusMarket.Models.Enums;

namespace CampusMarket.Models.ViewModels
{
    public class ProductCatalogViewModel
    {
        public IEnumerable<Listing> Listings { get; set; } = new List<Listing>();
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int TotalItems { get; set; }
        public int? CategoryId { get; set; }
        public string? SelectedCategoryName { get; set; }
        public string? SearchTerm { get; set; }
        public ProductCondition? Condition { get; set; }
        public CatalogSortOrder? SortBy { get; set; }
        public HashSet<int> FavoriteListingIds { get; set; } = new();

        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;
        public bool HasCustomSort => SortBy.HasValue && SortBy.Value != CatalogSortOrder.Newest;
        public bool HasSearchFilters => !string.IsNullOrWhiteSpace(SearchTerm) || Condition.HasValue;
        public bool HasActiveFilters => CategoryId.HasValue || !string.IsNullOrWhiteSpace(SearchTerm) || Condition.HasValue;
    }
}
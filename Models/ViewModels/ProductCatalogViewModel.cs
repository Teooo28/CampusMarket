namespace CampusMarket.Models.ViewModels
{
    public class ProductCatalogViewModel
    {
        public IEnumerable<Listing> Listings { get; set; } = new List<Listing>();
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int? CategoryId { get; set; }
        public string? SelectedCategoryName { get; set; }

        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;
    }
}
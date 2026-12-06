namespace CampusMarket.Models.ViewModels
{
    // Data for the cart page: the items of the logged-in user and their totals
    public class CartViewModel
    {
        public List<CartItem> Items { get; set; } = new List<CartItem>();

        public int TotalQuantity => Items.Sum(i => i.Quantity);

        public decimal TotalPrice => Items.Sum(i => (i.Listing?.Price ?? 0) * i.Quantity);
    }
}

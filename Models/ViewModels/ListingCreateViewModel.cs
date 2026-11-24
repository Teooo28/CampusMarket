using System.ComponentModel.DataAnnotations;
using CampusMarket.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CampusMarket.Models.ViewModels
{
    public class ListingCreateViewModel
    {
        [Required(ErrorMessage = "Title is required.")]
        [StringLength(150, ErrorMessage = "Title cannot exceed 150 characters.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Description is required.")]
        [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters.")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Price is required.")]
        [Range(0.01, 1000000, ErrorMessage = "Price must be greater than 0.")]
        public decimal? Price { get; set; }

        [Required(ErrorMessage = "Stock is required.")]
        [Range(0, 10000, ErrorMessage = "Stock must be 0 or greater.")]
        public int? Stock { get; set; }

        [Required(ErrorMessage = "Product condition is required.")]
        public ProductCondition? Condition { get; set; }

        [Required(ErrorMessage = "Category is required.")]
        [Display(Name = "Category")]
        public int? CategoryId { get; set; }

        [Required(ErrorMessage = "Product image is required.")]
        [Display(Name = "Product Image")]
        public IFormFile? ImageFile { get; set; }

        public IEnumerable<SelectListItem> Categories { get; set; } = new List<SelectListItem>();
    }
}
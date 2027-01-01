using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models.ViewModels
{
    public class FaqFormViewModel
    {
        [Required(ErrorMessage = "Question is required.")]
        [StringLength(300, ErrorMessage = "Question cannot exceed 300 characters.")]
        public string Question { get; set; } = string.Empty;

        [Required(ErrorMessage = "Answer is required.")]
        [StringLength(1000, ErrorMessage = "Answer cannot exceed 1000 characters.")]
        public string Answer { get; set; } = string.Empty;
    }

    public class ManageFaqsViewModel
    {
        public int ListingId { get; set; }
        public string ListingTitle { get; set; } = string.Empty;
        public List<Faq> Faqs { get; set; } = new();
        public FaqFormViewModel NewFaq { get; set; } = new();
    }
}
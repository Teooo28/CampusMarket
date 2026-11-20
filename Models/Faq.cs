using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public class Faq
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Question is required.")]
        [StringLength(300)]
        public string Question { get; set; } = string.Empty;

        [Required(ErrorMessage = "Answer is required.")]
        [StringLength(1000)]
        public string Answer { get; set; } = string.Empty;

        [Required]
        public int ListingId { get; set; }
        public Listing? Listing { get; set; }
    }
}
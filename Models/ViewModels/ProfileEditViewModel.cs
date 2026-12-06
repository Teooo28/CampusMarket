using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models.ViewModels
{
    // Data of the "Complete your profile" / "Edit profile" form
    public class ProfileEditViewModel
    {
        [Required]
        [RegularExpression(ProfileRules.UsernamePattern, ErrorMessage = ProfileRules.UsernameMessage)]
        [Display(Name = "Username")]
        public string Username { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        [Display(Name = "First name")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        [Display(Name = "Last name")]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [RegularExpression(ProfileRules.PhonePattern, ErrorMessage = ProfileRules.PhoneMessage)]
        [Display(Name = "Phone number")]
        public string PhoneNumber { get; set; } = string.Empty;
    }
}

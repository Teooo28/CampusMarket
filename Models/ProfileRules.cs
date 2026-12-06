namespace CampusMarket.Models
{
    // Validation rules shared by the registration form and the profile form, so they never get out of sync
    public static class ProfileRules
    {
        public const string UsernamePattern = @"^[a-zA-Z0-9_.]{3,30}$";
        public const string UsernameMessage = "Username must have 3-30 characters: letters, digits, underscore or dot.";

        public const string PhonePattern = @"^(\+40|0)7\d{8}$";
        public const string PhoneMessage = "Enter a valid Romanian mobile number, e.g. 07xxxxxxxx or +407xxxxxxxx.";
    }
}

namespace CampusMarket.Data
{
    // Central place for role names. Constants are required because [Authorize(Roles = ...)] only accepts compile-time constants.
    public static class AppRoles
    {
        public const string Admin = "Admin";
        public const string User = "User";
        public const string Seller = "Seller";
    }
}

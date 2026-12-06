using System.Security.Claims;
using CampusMarket.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CampusMarket.Data
{
    // Builds the list of claims written into the login cookie. We add the username, so the navbar can show it
    // and the app can tell "profile completed" without querying the database on every request.
    public class AppUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
    {
        public AppUserClaimsPrincipalFactory(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IOptions<IdentityOptions> options)
            : base(userManager, roleManager, options)
        {
        }

        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
        {
            var identity = await base.GenerateClaimsAsync(user);

            if (!string.IsNullOrEmpty(user.DisplayName))
            {
                identity.AddClaim(new Claim(AppClaims.Username, user.DisplayName));
            }

            return identity;
        }
    }
}

using CampusMarket.Data;
using CampusMarket.Models;
using CampusMarket.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;

        public ProfileController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        // GET: /Profile
        // "My Profile": the data given at registration
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        // GET: /Profile/Edit
        // Also the "Complete your profile" page: users without a username are sent here until they save it
        public async Task<IActionResult> Edit()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            return View(new ProfileEditViewModel
            {
                Username = user.DisplayName ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                PhoneNumber = user.PhoneNumber ?? string.Empty
            });
        }

        // POST: /Profile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProfileEditViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            // Two users cannot have the same username (the database has a unique index too)
            var taken = await _context.Users.AnyAsync(u => u.DisplayName == model.Username && u.Id != user.Id);
            if (taken)
            {
                ModelState.AddModelError(nameof(model.Username), "This username is already taken.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            user.DisplayName = model.Username;
            user.FirstName = model.FirstName.Trim();
            user.LastName = model.LastName.Trim();
            user.FullName = $"{user.FirstName} {user.LastName}";
            user.PhoneNumber = model.PhoneNumber;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            // The username lives in the login cookie, so the cookie is rebuilt to contain the new value
            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] = "Your profile was saved.";
            return RedirectToAction(nameof(Index));
        }
    }
}

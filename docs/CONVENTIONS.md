# Campus Market – Project Conventions

Read this file completely before writing or changing any code in this repository.
These rules exist so that code written by different people (and by different AI tools) fits together.

## Stack
ASP.NET Core MVC (.NET 10), C#, Entity Framework Core, SQL Server (LocalDB), ASP.NET Core Identity, Razor views, Bootstrap 5.

## 1. Language
- ALL code, comments, class/method/variable names, table/column names, UI texts, validation messages and commit messages are in **English**.
- No Romanian text anywhere in the repository (except the report, which is not in the repo).

## 2. Git
- Never commit directly to `main`. One branch per task: `feature/...`, `fix/...`, `refactor/...`.
- Pull `main` before starting a branch. Open a Pull Request to `main`; the other team member reviews and approves.
- Commit message style: `feat: ...`, `fix: ...`, `refactor: ...`, `docs: ...`.

## 3. Things that ALREADY exist – reuse them, never recreate them
- `Data/AppRoles.cs` – role names (`AppRoles.Admin`, `AppRoles.User`, `AppRoles.Seller`).
  Always write `[Authorize(Roles = AppRoles.Admin)]` and `User.IsInRole(AppRoles.Seller)`. **Never** write role names as plain strings.
- `Data/ApplicationDbContext.cs` – single DbContext. Relationships and delete behaviors are configured in `OnModelCreating`.
- `Models/ApplicationUser.cs` – the user class (extends `IdentityUser`). Never create another user class.
- `Models/Enums/AppEnums.cs` – `ProductCondition`, `ListingStatus`, `RequestStatus`.
- `Views/Shared/_Layout.cshtml` – the layout. Add navigation links there; do not create another layout.
- `Views/Shared/_Alerts.cshtml` – shows messages from `TempData["Success"]` and `TempData["Error"]`. It is rendered by the layout.
- `ViewComponents/CategoryMenuViewComponent` – dynamic category menu in the navbar.
- Admin and seller-request flow: `SellerRequestsController`, `AdminSellerRequestsController`.
- Listing approval (admin): `AdminListingsController`.
- Cart: `CartController` with POST `Cart/Add` (`listingId`, `quantity`, `returnUrl`), `Cart/UpdateQuantity`, `Cart/Remove`. Reuse `Cart/Add` for any "add to cart" button (e.g. from favorites); never create a second cart implementation.
- Reservations: `ReservationsController` (`Index` = My Reservations, `Received` = seller view, `Create` from the cart, `Confirm`, `Cancel`). A reservation has a `ReservationStatus` (Pending, Confirmed, Cancelled). Stock is decreased when it is created and given back when it is cancelled, always inside a transaction with `ExecuteUpdateAsync`.
- Demo data: `Data/DemoDataSeeder.cs` fills an empty database with users, listings (with generated pictures), reviews, favorites, cart, reservations, seller requests and notifications. It runs at startup only in Development and only if `DemoData:Enabled` is true in `appsettings.Development.json`; it adds nothing if the demo listings already exist. All demo accounts have the password `Demo123!` (see `docs/demo-data.md`). When you add a feature with its own data, add some demo data for it in the seeder.
- Navbar cart badge: `ViewComponents/CartCountViewComponent`.
- Seller badge with the number of Pending reservations (on the user menu button and next to "Reservations Received"): `ViewComponents/PendingReservationsCountViewComponent`. It is computed on the server at every page, so it drops when a reservation is confirmed or cancelled.
- Favorites: `FavoritesController` (`Index`, `Toggle`, `MoveToCart`, and `LoginToToggle`/`Resume` for visitors). One favorite per user and listing (unique index). A seller cannot favorite his own listing.
- Reviews: `ReviewsController` (`Create`, `Edit`, `Delete`, `DeleteRating`, `DeleteComment`). One review per user and listing (unique index on `ListingId` + `UserId`); a seller cannot review his own listing. `Listing.AverageRating` is recalculated after every change of a rating.
- Notifications: `Notification` model, `NotificationsController`, bell in the navbar (`ViewComponents/NotificationMenuViewComponent`). To notify a user, add a `Notification` (`UserId`, `Message`, `LinkUrl`) to the context and save it together with the action that caused it. ALWAYS wrap the text in `Notification.Fit(...)`: the column has 300 characters, and a longer text makes `SaveChanges` fail. Already used for: listing approved/rejected, seller request approved/rejected, new review, reservation confirmed/cancelled (a NEW reservation is not a notification: the seller sees the badge below).
- A new role (e.g. Seller after an approval) reaches the login cookie only at the next login, so messages must tell the user to log in again.
- User profile: `ApplicationUser` has `DisplayName` (the username: unique, chosen by the user, shown in the UI; not named `Username` because SQL Server column names ignore case and it would clash with `UserName`), `FirstName`, `LastName`; the phone is `IdentityUser.PhoneNumber`. Login is with EMAIL: never change `IdentityUser.UserName` (it stays equal to the email). The username is also a claim in the login cookie (`AppClaims.Username`); read it with `User.FindFirst(AppClaims.Username)?.Value`. Old accounts without a username are redirected to `Profile/Edit` by a middleware in `Program.cs`. Shared validation rules: `Models/ProfileRules.cs`.

## 4. Messages to the user
- After a successful POST use `TempData["Success"] = "..."`; for errors use `TempData["Error"] = "..."`.
- Do NOT add your own alert blocks for these keys inside views – the layout already displays them.

## 5. Controllers
- Inject `ApplicationDbContext` through the constructor.
- Protect with `[Authorize(Roles = AppRoles.X)]` (class or action level).
- Every POST action has `[HttpPost]` and `[ValidateAntiForgeryToken]`.
- Use Post/Redirect/Get: after a successful POST return `RedirectToAction(...)`, never `View(...)`.
- State-changing actions (create, edit, delete, approve, add to cart...) are always POST, never GET.
- Validate in the controller too (`ModelState.IsValid`), not only in the browser.
- Get the current user id with `User.FindFirstValue(ClaimTypes.NameIdentifier)`.

## 6. Models, forms and ViewModels
- Forms that receive user input use a **ViewModel** (`Models/ViewModels/`), not the entity directly, whenever the entity has fields the user must not set (Status, SellerId, CreatedAt, AverageRating, ImagePath...).
- If an entity is used directly in a POST action, restrict it with `[Bind("Field1,Field2")]`.
- `[Required]` has no effect on non-nullable value types (`int`, `decimal`, enums). For "required" numeric/enum fields in a ViewModel use nullable types (`decimal?`, `int?`) together with `[Required]`.
- Listing image upload: the ViewModel has an `IFormFile` property; the controller saves the file under `wwwroot/uploads/` and stores the path in `Listing.ImagePath`.
- Image processing uses **SkiaSharp** (MIT license). Do NOT add `SixLabors.ImageSharp`: version 4.x needs a license key at build time and `dotnet publish` / Docker build fails without it.
- Enums shown to users: add `[Display(Name = "...")]` to the enum member and print it with `@value.GetDisplayName()` (from `CampusMarket.Helpers`), never `@value` directly (it would show "LikeNew").
- Any change to a model requires a new EF migration (`Add-Migration <Name>` in Package Manager Console). Tell the team before creating one, to avoid conflicting migrations.

## 7. Views
- Do NOT wrap view content in `<div class="container">`; the layout already provides the container.
- Use Bootstrap 5 classes. Custom styles go in `wwwroot/css/site.css`.
- Forms: `asp-action`, `asp-for`, `asp-validation-for`, and at the end `@section Scripts { <partial name="_ValidationScriptsPartial" /> }` for client-side validation.
- Every page must be reachable through a link or button (no page that can only be opened by typing the URL).
- A button that needs a logged-in user must not post to an `[Authorize]` action for visitors (the redirect after login is a GET, so a POST-only action would answer HTTP 405). Visitors get a form that posts to an `[AllowAnonymous]` action which remembers the wish in `TempData` and sends them to the login page; see "Log in to add to cart" (`Cart/LoginToAdd` and `Cart/Resume`).
- After adding to the cart, set `TempData["CartAddedTitle"]` and `TempData["CartAddedImage"]` (done by `CartController`): the layout shows the "Added to your cart" window (`Views/Shared/_CartAddedModal.cshtml`).

## 8. Database
- Never delete or edit existing migration files. Only add new ones.
- Unique constraints are configured in `OnModelCreating` (e.g. category name, favorite per user+listing, review per user+listing). Also catch `DbUpdateException` where two clicks at the same moment can hit the index.
- Only listings with `Status == ListingStatus.Approved` are visible to visitors and in the catalog.

## 9. Running and Docker
- The project must start with `docker compose up --build` (see README.md). After adding packages or changing code, make sure the Docker build still succeeds (`dotnet publish -c Release` is used there).
- Secrets and environment-specific values go in `.env` (ignored by Git); add new variables to `.env.example` and to `docker-compose.yml`.
- Files uploaded at runtime live in `wwwroot/uploads/` (ignored by Git, stored in a Docker volume). `app.UseStaticFiles()` in `Program.cs` serves them: do not remove it.
- Do not select related data you do not display (e.g. `.Include(l => l.Seller)` on public pages loads the whole user row).
- Public pages must not show private data (email, phone) of other users.

## 10. Do not
- Do not rename or move existing files/classes without telling the team.
- Do not change `Program.cs`, `ApplicationDbContext.cs` or `_Layout.cshtml` for unrelated reasons.
- Do not commit passwords, API keys or tokens (use User Secrets for the AI API key).
- Do not leave unused `using` lines, commented-out code or Romanian comments.

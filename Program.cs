using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CampusMarket.Data;
using CampusMarket.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
// Register the EF Core database context and point it to SQL Server (connection string from appsettings.json).
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Register ASP.NET Core Identity (users, login, register) and enable roles (Admin, User, Seller) stored in the database.
builder.Services.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
// Adds the username to the login cookie (see AppUserClaimsPrincipalFactory)
builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, AppUserClaimsPrincipalFactory>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Apply pending EF Core migrations and seed initial data at startup (roles + admin account).
// A manual scope is needed because these services are request-scoped.
using (var scope = app.Services.CreateScope())
{
    // Creates the database and tables if they do not exist (needed when the app starts in a fresh Docker container).
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await dbContext.Database.MigrateAsync();

    await RoleSeeder.SeedRolesAsync(scope.ServiceProvider);
    await RoleSeeder.SeedAdminAsync(scope.ServiceProvider);

    // Demo data for tests and presentations (accounts, listings, reviews, reservations...).
    // Only in Development and only when "DemoData:Enabled" is true in appsettings.Development.json.
    if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("DemoData:Enabled"))
    {
        await DemoDataSeeder.SeedAsync(scope.ServiceProvider);
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
// Serves files added at runtime (e.g. uploaded listing images in wwwroot/uploads); MapStaticAssets only knows build-time files.
app.UseStaticFiles();
app.UseRouting();

// A logged-in user without a username (old accounts) is sent to "Complete your profile" before using the site.
// Files (css, js, images) and the profile and logout pages are left alone.
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    var needsProfile = context.User.Identity?.IsAuthenticated == true
        && !context.User.HasClaim(c => c.Type == AppClaims.Username)
        && !Path.HasExtension(path.Value)
        && !path.StartsWithSegments("/Profile/Edit", StringComparison.OrdinalIgnoreCase)
        && !path.StartsWithSegments("/Identity/Account/Logout", StringComparison.OrdinalIgnoreCase);

    if (needsProfile)
    {
        context.Response.Redirect("/Profile/Edit");
        return;
    }

    await next();
});

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();

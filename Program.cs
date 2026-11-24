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

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();

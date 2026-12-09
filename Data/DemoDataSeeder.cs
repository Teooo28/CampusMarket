using CampusMarket.Models;
using CampusMarket.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace CampusMarket.Data;

// Fills the database with demo data (users, listings with generated pictures, reviews, favorites, cart, reservations,
// seller requests and notifications), so every feature can be shown without typing data by hand.
// Runs only in Development and only if "DemoData:Enabled" is true. Safe to run on every startup (idempotent):
// if the demo listings already exist, nothing is added. The random numbers use a fixed seed, so the data is always the same.
public static class DemoDataSeeder
{
    // Every demo account has this password; the emails are seller1@demo.test, buyer1@demo.test, requester1@demo.test ...
    public const string DemoPassword = "Demo123!";

    private record Person(string First, string Last, string Username);

    private record ListingSeed(int Category, string Title, string Description, decimal Price, ProductCondition Condition);

    private static readonly string[] CategoryNames =
    {
        "Books & Course Notes", "Electronics", "Furniture & Decor", "Clothing & Accessories",
        "Sports & Hobbies", "Kitchen & Appliances", "Stationery & Supplies", "Bikes & Transport"
    };

    // Two colors (top-left and bottom-right of the gradient) for the picture of each category
    private static readonly (string, string)[] CategoryColors =
    {
        ("#4F46E5", "#7C3AED"), ("#0EA5E9", "#2563EB"), ("#D97706", "#B45309"), ("#DB2777", "#9D174D"),
        ("#16A34A", "#0F766E"), ("#EA580C", "#C2410C"), ("#0891B2", "#155E75"), ("#65A30D", "#3F6212")
    };

    private static readonly Person[] SellerPeople =
    {
        new("Andrei", "Popescu", "andrei_p"), new("Maria", "Ionescu", "maria.ionescu"),
        new("Radu", "Dumitrescu", "radu_d"), new("Elena", "Stan", "elena_s")
    };

    private static readonly Person[] BuyerPeople =
    {
        new("Ioan", "Marin", "ioan_m"), new("Ana", "Georgescu", "ana.g"), new("Mihai", "Constantin", "mihai_c"),
        new("Sofia", "Barbu", "sofia_b"), new("Vlad", "Tudor", "vlad_t"), new("Diana", "Munteanu", "diana_m"),
        new("Cristian", "Radu", "cristi_r"), new("Bianca", "Lazar", "bianca_l")
    };

    private static readonly Person[] RequesterPeople =
    {
        new("Paul", "Neagu", "paul_n"), new("Laura", "Iliescu", "laura_i")
    };

    private static readonly ListingSeed[] Listings =
    {
        // 0 - Books & Course Notes
        new(0, "Calculus Textbook - Stewart, 8th ed.", "Clean copy with only a few pencil notes in the first chapters. Perfect for first-year math and engineering courses.", 85m, ProductCondition.LikeNew),
        new(0, "Introduction to Algorithms (CLRS), 3rd edition", "Hardcover, highlighted in yellow in chapters 1-10. A must have for the algorithms course.", 120m, ProductCondition.Used),
        new(0, "Handwritten Notes - Linear Algebra", "Complete, neatly written notes for the whole semester, with solved exercises. A scanned PDF copy is included.", 25m, ProductCondition.LikeNew),
        new(0, "Operating Systems Concepts (Silberschatz), 10th ed.", "Bought for the OS course and used for one semester. No missing pages.", 95m, ProductCondition.Used),
        new(0, "English-Romanian Dictionary, Oxford", "Large hardcover dictionary, still in great shape. Useful for translation classes.", 40m, ProductCondition.LikeNew),
        new(0, "Physics Problem Set Collection", "Printed and bound collection of solved physics problems from the last three years.", 30m, ProductCondition.New),
        // 1 - Electronics
        new(1, "Wireless Bluetooth Headphones", "Over-ear, around 25 hours of battery, works perfectly. Original box and cable included.", 150m, ProductCondition.LikeNew),
        new(1, "USB-C Hub 7-in-1", "HDMI, three USB 3.0 ports, SD reader and USB-C charging. Used for a few months.", 60m, ProductCondition.Used),
        new(1, "Mechanical Keyboard, Brown Switches", "Compact 75% layout with white backlight. Comfortable for coding and typing.", 180m, ProductCondition.LikeNew),
        new(1, "Portable Power Bank 20000 mAh", "Charges a phone about four times. Two USB ports and one USB-C port.", 70m, ProductCondition.New),
        new(1, "27-inch Full HD Monitor", "IPS panel with HDMI and DisplayPort, no dead pixels. Pick up only.", 420m, ProductCondition.Used),
        new(1, "Wireless Mouse", "Ergonomic and silent, works with a USB receiver. Battery included.", 35m, ProductCondition.New),
        // 2 - Furniture & Decor
        new(2, "Desk Lamp with Adjustable Arm", "LED lamp with three brightness levels. Ideal for late study sessions.", 45m, ProductCondition.LikeNew),
        new(2, "Small Bookshelf, 4 Shelves", "White wood, easy to assemble and take apart. Fits perfectly in a dorm room.", 110m, ProductCondition.Used),
        new(2, "Office Chair with Wheels", "Adjustable height and comfortable back support. A small scratch on one arm.", 150m, ProductCondition.Used),
        new(2, "Wall Mirror 50x70 cm", "Simple black frame, mounting kit included.", 55m, ProductCondition.New),
        new(2, "Fluffy Rug 120x170", "Soft grey rug, washed once. Makes a dorm room feel cozy.", 65m, ProductCondition.LikeNew),
        new(2, "Folding Desk", "Light and stable, folds flat in seconds. Great for small rooms.", 90m, ProductCondition.Used),
        // 3 - Clothing & Accessories
        new(3, "Faculty Hoodie, size M", "Dark blue hoodie with the faculty logo, worn only a few times.", 60m, ProductCondition.LikeNew),
        new(3, "Winter Jacket, size L", "Warm and windproof, with a detachable hood. Cleaned and ready for winter.", 180m, ProductCondition.Used),
        new(3, "Leather Backpack", "Fits a 15-inch laptop and has plenty of pockets. All zippers work perfectly.", 130m, ProductCondition.LikeNew),
        new(3, "Running Shoes, size 42", "Worn for about two months, still plenty of grip. Cleaned.", 120m, ProductCondition.Used),
        new(3, "Wool Scarf and Gloves Set", "Brand new and never worn, still with the tag.", 50m, ProductCondition.New),
        new(3, "Formal Shirt, size M, White", "Worn once for an interview. Ironed and ready to use.", 40m, ProductCondition.LikeNew),
        // 4 - Sports & Hobbies
        new(4, "Yoga Mat, 6 mm", "Non-slip surface, rolled up with a carrying strap.", 40m, ProductCondition.LikeNew),
        new(4, "Acoustic Guitar for Beginners", "Comes with a soft case, a tuner and spare strings. Easy to play.", 280m, ProductCondition.Used),
        new(4, "Dumbbell Set 2 x 5 kg", "Rubber coated, perfect for workouts in the dorm.", 75m, ProductCondition.Used),
        new(4, "Chess Set, Wooden", "Hand-made pieces and a folding board. Great for games with friends.", 85m, ProductCondition.New),
        new(4, "Football, Size 5", "Official size, barely used, inflated and ready to play.", 45m, ProductCondition.LikeNew),
        new(4, "Sketchbook and Drawing Pencils Set", "A4 sketchbook with 50 pages and 12 graphite pencils. Never used.", 55m, ProductCondition.New),
        // 5 - Kitchen & Appliances
        new(5, "Electric Kettle 1.7 L", "Automatic shut-off, boils water in under two minutes.", 55m, ProductCondition.LikeNew),
        new(5, "Mini Fridge 50 L", "Quiet and efficient, perfect for a dorm room. Defrosted and cleaned.", 350m, ProductCondition.Used),
        new(5, "Microwave Oven 700 W", "Works perfectly, with a small mark on the door.", 180m, ProductCondition.Used),
        new(5, "Non-stick Pan Set (3 pieces)", "Different sizes, barely used, without scratches.", 90m, ProductCondition.LikeNew),
        new(5, "Blender for Smoothies", "500 W, with two travel bottles. Used only a handful of times.", 80m, ProductCondition.LikeNew),
        new(5, "Cutlery and Plates Set for 4", "Simple white plates and stainless steel cutlery for four people.", 60m, ProductCondition.New),
        // 6 - Stationery & Supplies
        new(6, "Scientific Calculator Casio fx-991", "Allowed in most exams. Works perfectly, batteries included.", 70m, ProductCondition.Used),
        new(6, "A4 Notebook Pack (5 pieces)", "Squared pages and hard covers, still in the original wrapping.", 35m, ProductCondition.New),
        new(6, "Whiteboard 60x90 cm with Markers", "Magnetic, comes with four markers and an eraser.", 85m, ProductCondition.New),
        new(6, "Fountain Pen Set", "Elegant pen with ink cartridges, a great gift for a student.", 65m, ProductCondition.New),
        new(6, "Drawing Tablet, Small Size", "Pen tablet for notes and sketches, works on Windows and Mac.", 160m, ProductCondition.Used),
        new(6, "Desk Organizer, Wood", "Compartments for pens, notes and a phone. Keeps the desk tidy.", 30m, ProductCondition.LikeNew),
        // 7 - Bikes & Transport
        new(7, "City Bike, 28-inch", "Comfortable seat, new tires and lights included. Perfect to reach the faculty.", 450m, ProductCondition.Used),
        new(7, "Bike Helmet, size M", "Adjustable and well ventilated, with no cracks. Worn only a few times.", 50m, ProductCondition.LikeNew),
        new(7, "Electric Scooter", "25 km range, folds easily. A new battery was installed last month.", 900m, ProductCondition.Used),
        new(7, "Bike Lock, Heavy Duty", "Steel chain with a key, two keys included.", 40m, ProductCondition.New),
        new(7, "Phone Holder for Bike", "Universal holder that fits all phones, easy to install.", 25m, ProductCondition.New),
        new(7, "Backpack Rain Cover", "Waterproof cover with a reflective strip. Fits backpacks of 20 to 35 L.", 20m, ProductCondition.New)
    };

    // One English search word per listing (same order as Listings): used to download a matching photo
    private static readonly string[] ImageKeywords =
    {
        "textbook", "books", "notebook", "books", "dictionary", "physics",
        "headphones", "usb", "keyboard", "battery", "monitor", "computermouse",
        "lamp", "bookshelf", "chair", "mirror", "rug", "desk",
        "hoodie", "jacket", "backpack", "sneakers", "scarf", "shirt",
        "yoga", "guitar", "dumbbell", "chess", "soccerball", "sketchbook",
        "kettle", "refrigerator", "microwave", "cookware", "blender", "cutlery",
        "calculator", "notebook", "whiteboard", "fountainpen", "tablet", "desk",
        "bicycle", "helmet", "scooter", "padlock", "smartphone", "rain"
    };

    private static readonly string[] PositiveComments =
    {
        "Exactly as described, the seller was friendly and quick. Recommended!",
        "Great condition and a fair price. Very happy with it.",
        "Better than I expected, thank you!",
        "Fast and easy, I picked it up the same day.",
        "Perfect for a student budget. Would buy from this seller again.",
        "Works great, no problems at all.",
        "The photos match the item. Everything went smoothly.",
        "Very good quality for this price."
    };

    private static readonly string[] NeutralComments =
    {
        "It is okay for the price, but it shows some signs of use.",
        "Does the job. The description could have been a bit more detailed.",
        "Fine overall, nothing special.",
        "Good, but I had to wait a little to meet the seller.",
        "Acceptable condition, as expected from a used item."
    };

    private static readonly string[] NegativeComments =
    {
        "It was in worse shape than in the photos.",
        "Not worth the price in my opinion.",
        "A part was missing and the seller did not mention it.",
        "Too many scratches, I expected more.",
        "It stopped working after a few days."
    };

    private static readonly string[] RejectionReasons =
    {
        "The photo is too dark. Please upload a clearer image and describe the condition in more detail.",
        "Please add more details about what is included and why the item is sold.",
        "The description is too short. Please explain the condition of the item."
    };

    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var environment = services.GetRequiredService<IWebHostEnvironment>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DemoDataSeeder");

        try
        {
            var rng = new Random(2026);

            // 1. Accounts (created through UserManager so the passwords are hashed correctly)
            var sellers = await EnsureUsersAsync(userManager, SellerPeople, "seller", isSeller: true, rng);
            var buyers = await EnsureUsersAsync(userManager, BuyerPeople, "buyer", isSeller: false, rng);
            var requesters = await EnsureUsersAsync(userManager, RequesterPeople, "requester", isSeller: false, rng);

            // 2. Everything else is added only once: if the demo listings exist, we stop here
            var sellerIds = sellers.Select(s => s.Id).ToList();
            if (await context.Listings.AnyAsync(l => sellerIds.Contains(l.SellerId)))
            {
                return;
            }

            await SeedDataAsync(context, environment, sellers, buyers, requesters, rng);
            logger.LogInformation("Demo data was added. Log in with seller1@demo.test or buyer1@demo.test (password: {Password}).", DemoPassword);
        }
        catch (Exception ex)
        {
            // A problem with demo data must never stop the application from starting
            logger.LogError(ex, "The demo data could not be added.");
        }
    }

    private static async Task<List<ApplicationUser>> EnsureUsersAsync(
        UserManager<ApplicationUser> userManager, Person[] people, string prefix, bool isSeller, Random rng)
    {
        var users = new List<ApplicationUser>();

        for (var i = 0; i < people.Length; i++)
        {
            var person = people[i];
            var email = $"{prefix}{i + 1}@demo.test";

            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email, // login is with the email, so UserName stays equal to it
                    Email = email,
                    EmailConfirmed = true,
                    FirstName = person.First,
                    LastName = person.Last,
                    FullName = $"{person.First} {person.Last}",
                    DisplayName = person.Username,
                    PhoneNumber = $"0712{users.Count + 1:D2}{prefix.Length:D1}{i:D3}",
                    CreatedAt = DateTime.UtcNow.AddDays(-rng.Next(60, 120))
                };

                var result = await userManager.CreateAsync(user, DemoPassword);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create {email}: " + string.Join("; ", result.Errors.Select(e => e.Description)));
                }

                await userManager.AddToRoleAsync(user, AppRoles.User);
                if (isSeller)
                {
                    await userManager.AddToRoleAsync(user, AppRoles.Seller);
                }
            }

            users.Add(user);
        }

        return users;
    }

    private static async Task SeedDataAsync(
        ApplicationDbContext context, IWebHostEnvironment environment,
        List<ApplicationUser> sellers, List<ApplicationUser> buyers, List<ApplicationUser> requesters, Random rng)
    {
        var now = DateTime.UtcNow;

        // Pictures first (a download can take a few seconds, so it is done outside the database transaction)
        var imagePaths = await CreateImagesAsync(environment.WebRootPath);

        // All the data is saved together: if something fails, nothing is kept and the next start tries again
        await using var transaction = await context.Database.BeginTransactionAsync();

        // ---- Categories (an existing category with the same name is reused) ----
        var categories = new List<Category>();
        foreach (var name in CategoryNames)
        {
            var category = await context.Categories.FirstOrDefaultAsync(c => c.Name == name);
            if (category == null)
            {
                category = new Category { Name = name };
                context.Categories.Add(category);
            }
            categories.Add(category);
        }

        // ---- Listings ----
        var listings = new List<Listing>();
        for (var i = 0; i < Listings.Length; i++)
        {
            var seed = Listings[i];
            var status = ListingStatus.Approved;
            string? feedback = null;

            if (i % 16 == 9)
            {
                status = ListingStatus.Rejected;
                feedback = RejectionReasons[(i / 16) % RejectionReasons.Length];
            }
            else if (i % 12 == 5)
            {
                status = ListingStatus.Pending;
            }

            listings.Add(new Listing
            {
                Title = seed.Title,
                Description = seed.Description,
                ImagePath = imagePaths[i],
                Price = seed.Price,
                Stock = i % 10 == 3 ? 0 : rng.Next(1, 9),
                Condition = seed.Condition,
                Status = status,
                AdminFeedback = feedback,
                CreatedAt = now.AddDays(-rng.Next(3, 70)).AddMinutes(-rng.Next(0, 1440)),
                Category = categories[seed.Category],
                Seller = sellers[i % sellers.Count]
            });
        }
        context.Listings.AddRange(listings);

        var approved = listings.Where(l => l.Status == ListingStatus.Approved).ToList();

        // ---- Reviews (one per buyer and listing; average rating calculated like in ReviewsController) ----
        var reviews = new List<Review>();
        foreach (var listing in approved)
        {
            var reviewers = buyers.OrderBy(_ => rng.Next()).Take(rng.Next(0, 7)).ToList();
            foreach (var reviewer in reviewers)
            {
                var roll = rng.NextDouble();
                var rating = roll < 0.45 ? 5 : roll < 0.75 ? 4 : roll < 0.88 ? 3 : roll < 0.95 ? 2 : 1;

                var kind = rng.NextDouble();
                int? finalRating = kind < 0.15 ? null : rating;           // comment only
                var withComment = kind < 0.15 || kind >= 0.30;            // stars only when 0.15 <= kind < 0.30

                string? comment = null;
                if (withComment)
                {
                    var pool = finalRating == null
                        ? (rng.Next(2) == 0 ? PositiveComments : NeutralComments)
                        : rating >= 4 ? PositiveComments : rating == 3 ? NeutralComments : NegativeComments;
                    comment = pool[rng.Next(pool.Length)];
                }

                var review = new Review
                {
                    Listing = listing,
                    User = reviewer,
                    Rating = finalRating,
                    Comment = comment,
                    CreatedAt = listing.CreatedAt.AddDays(rng.Next(1, 30)).AddMinutes(rng.Next(0, 1440))
                };
                if (review.CreatedAt > now)
                {
                    review.CreatedAt = now.AddHours(-rng.Next(1, 48));
                }
                reviews.Add(review);
            }

            var ratings = reviews.Where(r => r.Listing == listing && r.Rating.HasValue).Select(r => r.Rating!.Value).ToList();
            listing.AverageRating = ratings.Count > 0 ? Math.Round(ratings.Average(), 2) : 0.0;
        }
        context.Reviews.AddRange(reviews);

        // ---- Reservations (the stock goes down for Pending and Confirmed ones, like in ReservationsController) ----
        var reservations = new List<(Reservation Reservation, bool CancelledBySeller)>();

        void AddReservation(Listing listing, ApplicationUser buyer, ReservationStatus status)
        {
            var quantity = rng.Next(1, 3);
            if (listing.Stock < quantity)
            {
                return;
            }

            if (status != ReservationStatus.Cancelled)
            {
                listing.Stock -= quantity;
            }

            reservations.Add((new Reservation
            {
                Listing = listing,
                User = buyer,
                Quantity = quantity,
                TotalPrice = listing.Price * quantity,
                Status = status,
                ReservedAt = now.AddDays(-rng.Next(0, 20)).AddMinutes(-rng.Next(0, 1440))
            }, status == ReservationStatus.Cancelled && rng.Next(2) == 0));
        }

        // Every seller gets some Pending reservations, so the badge in the menu has something to show
        foreach (var seller in sellers)
        {
            var sellerListings = approved.Where(l => l.Seller == seller && l.Stock >= 2).Take(3).ToList();
            foreach (var listing in sellerListings)
            {
                AddReservation(listing, buyers[rng.Next(buyers.Count)], ReservationStatus.Pending);
            }
        }

        for (var n = 0; n < 30; n++)
        {
            var listing = approved[rng.Next(approved.Count)];
            var roll = rng.NextDouble();
            var status = roll < 0.35 ? ReservationStatus.Pending : roll < 0.75 ? ReservationStatus.Confirmed : ReservationStatus.Cancelled;
            AddReservation(listing, buyers[rng.Next(buyers.Count)], status);
        }
        context.Reservations.AddRange(reservations.Select(r => r.Reservation));

        // ---- Favorites (a buyer saves a listing only once: unique index) ----
        foreach (var buyer in buyers)
        {
            foreach (var listing in approved.OrderBy(_ => rng.Next()).Take(rng.Next(4, 9)))
            {
                context.Favorites.Add(new Favorite
                {
                    User = buyer,
                    Listing = listing,
                    AddedAt = now.AddDays(-rng.Next(0, 25)).AddMinutes(-rng.Next(0, 1440))
                });
            }
        }

        // ---- Cart (the first five buyers have items waiting in the cart) ----
        foreach (var buyer in buyers.Take(5))
        {
            foreach (var listing in approved.Where(l => l.Stock >= 2).OrderBy(_ => rng.Next()).Take(rng.Next(1, 4)))
            {
                context.CartItems.Add(new CartItem { User = buyer, Listing = listing, Quantity = 1 });
            }
        }

        // ---- Seller requests: approved for the sellers, two waiting for the admin, one rejected ----
        foreach (var seller in sellers)
        {
            var created = now.AddDays(-rng.Next(40, 90));
            context.SellerRequests.Add(new SellerRequest
            {
                User = seller,
                Status = RequestStatus.Approved,
                Reason = "I would like to sell my old books and equipment to other students.",
                CreatedAt = created,
                ReviewedAt = created.AddDays(1)
            });
        }
        foreach (var requester in requesters)
        {
            context.SellerRequests.Add(new SellerRequest
            {
                User = requester,
                Status = RequestStatus.Pending,
                Reason = "I am finishing my studies and want to sell my course materials.",
                CreatedAt = now.AddDays(-rng.Next(1, 5))
            });
        }
        context.SellerRequests.Add(new SellerRequest
        {
            User = buyers[^1],
            Status = RequestStatus.Rejected,
            Reason = "I want to sell things.",
            CreatedAt = now.AddDays(-12),
            ReviewedAt = now.AddDays(-11)
        });

        // The notifications contain links with ids, so everything above is saved first
        await context.SaveChangesAsync();

        // ---- Notifications (same texts as the real events of the application) ----
        var notifications = new List<Notification>();

        void Notify(ApplicationUser user, string message, string? link, DateTime when)
        {
            notifications.Add(new Notification
            {
                UserId = user.Id,
                Message = Notification.Fit(message),
                LinkUrl = link,
                IsRead = rng.NextDouble() < 0.65,
                CreatedAt = when > now ? now.AddMinutes(-rng.Next(5, 600)) : when
            });
        }

        foreach (var seller in sellers)
        {
            Notify(seller, "Congratulations! Your seller request was approved. Log out and log in again to start posting listings.",
                "/", now.AddDays(-rng.Next(30, 80)));
        }

        foreach (var listing in listings)
        {
            var link = $"/Listings/Details/{listing.Id}";
            if (listing.Status == ListingStatus.Approved)
            {
                Notify(listing.Seller!, $"Your listing '{listing.Title}' was approved and is now live!", link, listing.CreatedAt.AddHours(5));
            }
            else if (listing.Status == ListingStatus.Rejected)
            {
                Notify(listing.Seller!, $"Your listing '{listing.Title}' was rejected. Reason: {listing.AdminFeedback}", link, listing.CreatedAt.AddHours(5));
            }
        }

        foreach (var review in reviews.Where(_ => rng.NextDouble() < 0.3))
        {
            Notify(review.Listing!.Seller!, $"Someone left a new review on your listing '{review.Listing.Title}'.",
                $"/Listings/Details/{review.Listing.Id}", review.CreatedAt.AddMinutes(1));
        }

        foreach (var (reservation, cancelledBySeller) in reservations)
        {
            var title = reservation.Listing!.Title;
            if (reservation.Status == ReservationStatus.Confirmed)
            {
                Notify(reservation.User!, $"Your reservation for '{title}' was confirmed by the seller.", "/Reservations", reservation.ReservedAt.AddHours(3));
            }
            else if (reservation.Status == ReservationStatus.Cancelled && cancelledBySeller)
            {
                Notify(reservation.User!, $"Your reservation for '{title}' was cancelled by the seller.", "/Reservations", reservation.ReservedAt.AddHours(3));
            }
            else if (reservation.Status == ReservationStatus.Cancelled)
            {
                Notify(reservation.Listing.Seller!, $"A reservation for your listing '{title}' was cancelled by the buyer.", "/Reservations/Received", reservation.ReservedAt.AddHours(3));
            }
        }

        context.Notifications.AddRange(notifications);
        await context.SaveChangesAsync();

        await transaction.CommitAsync();
    }

    // Creates the picture of every listing and returns the paths (like the real uploads, /uploads/...).
    // For each listing, in this order:
    //   1. your own photo from Data/DemoAssets/Photos (the file name starts with the listing number, e.g. 07.jpg);
    //   2. a photo downloaded for the product (LoremFlickr gives a random Creative Commons photo for a search word;
    //      the same number always gives the same photo);
    //   3. a colored card with the title (when the internet is not reachable or a download fails).
    private static async Task<string[]> CreateImagesAsync(string webRootPath)
    {
        var folder = Path.Combine(webRootPath, "uploads");
        Directory.CreateDirectory(folder);

        var ownPhotos = FindOwnPhotos();
        var missing = Enumerable.Range(0, Listings.Length).Where(i => !ownPhotos.ContainsKey(i)).ToList();

        var photos = new byte[]?[Listings.Length];
        if (missing.Count > 0)
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

            // The first download is a test: if even this one fails (no internet), we do not wait for many timeouts
            var first = missing[0];
            photos[first] = await DownloadPhotoAsync(http, first) ?? await DownloadPhotoAsync(http, first);
            if (photos[first] != null)
            {
                using var limiter = new SemaphoreSlim(6); // at most 6 downloads at the same time
                var downloads = missing.Skip(1).Select(async i =>
                {
                    await limiter.WaitAsync();
                    try
                    {
                        photos[i] = await DownloadPhotoAsync(http, i);
                    }
                    finally
                    {
                        limiter.Release();
                    }
                });
                await Task.WhenAll(downloads);
            }
        }

        var typeface = LoadFont();
        var paths = new string[Listings.Length];
        for (var i = 0; i < Listings.Length; i++)
        {
            var fileName = $"demo-photo-{i + 1:D2}.jpg";
            var filePath = Path.Combine(folder, fileName);

            var saved = false;
            if (ownPhotos.TryGetValue(i, out var ownPath))
            {
                saved = TrySaveAsJpeg(File.ReadAllBytes(ownPath), filePath);
            }
            if (!saved && photos[i] != null)
            {
                saved = TrySaveAsJpeg(photos[i]!, filePath);
            }
            if (!saved)
            {
                DrawCard(filePath, Listings[i].Title, Listings[i].Category, typeface);
            }

            paths[i] = $"/uploads/{fileName}";
        }

        typeface?.Dispose();
        return paths;
    }

    // Finds the photos put by hand in Data/DemoAssets/Photos. The file name must start with the listing number
    // (01-... to 48-...), for example "07.jpg" or "07-headphones.png". The result maps listing index -> file.
    private static Dictionary<int, string> FindOwnPhotos()
    {
        var result = new Dictionary<int, string>();
        var folder = Path.Combine(AppContext.BaseDirectory, "Data", "DemoAssets", "Photos");
        if (!Directory.Exists(folder))
        {
            return result;
        }

        var extensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        foreach (var file in Directory.GetFiles(folder))
        {
            if (!extensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
            {
                continue;
            }

            var name = Path.GetFileName(file);
            var digits = new string(name.TakeWhile(char.IsDigit).ToArray());
            if (int.TryParse(digits, out var number) && number >= 1 && number <= Listings.Length)
            {
                result[number - 1] = file;
            }
        }

        return result;
    }

    // Decodes a picture and saves it as an 800x600 JPEG: the picture is scaled to cover the frame and the part
    // outside is cut (centered), like the upload of a listing. Returns false if the bytes are not a valid picture.
    private static bool TrySaveAsJpeg(byte[] source, string filePath)
    {
        try
        {
            const int targetWidth = 800;
            const int targetHeight = 600;

            using var original = SKBitmap.Decode(source);
            if (original == null)
            {
                return false;
            }

            var scale = Math.Max((float)targetWidth / original.Width, (float)targetHeight / original.Height);
            var cropWidth = targetWidth / scale;
            var cropHeight = targetHeight / scale;
            var area = new SKRect(
                (original.Width - cropWidth) / 2, (original.Height - cropHeight) / 2,
                (original.Width + cropWidth) / 2, (original.Height + cropHeight) / 2);

            using var surface = SKSurface.Create(new SKImageInfo(targetWidth, targetHeight));
            surface.Canvas.Clear(SKColors.White);
            using var image = SKImage.FromBitmap(original);
            surface.Canvas.DrawImage(image, area, new SKRect(0, 0, targetWidth, targetHeight),
                new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), null);

            using var snapshot = surface.Snapshot();
            using var data = snapshot.Encode(SKEncodedImageFormat.Jpeg, 85);
            File.WriteAllBytes(filePath, data.ToArray());
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Downloads one 800x600 photo for the listing with this index; null if anything goes wrong
    private static async Task<byte[]?> DownloadPhotoAsync(HttpClient http, int index)
    {
        try
        {
            var bytes = await http.GetByteArrayAsync($"https://loremflickr.com/800/600/{ImageKeywords[index]}?lock={index + 1}");

            // Make sure it really is a picture (not an error page)
            using var bitmap = SKBitmap.Decode(bytes);
            return bitmap != null ? bytes : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    // The font file is copied next to the application (see the .csproj). A Linux container has no fonts installed,
    // so without this file the titles would be invisible there.
    private static SKTypeface? LoadFont()
    {
        var fontPath = Path.Combine(AppContext.BaseDirectory, "Data", "DemoAssets", "DejaVuSans-Bold.ttf");
        return File.Exists(fontPath) ? SKTypeface.FromFile(fontPath) : null;
    }

    // Draws a colored 800x600 card with the title of the listing (used when no photo could be downloaded)
    private static void DrawCard(string filePath, string title, int categoryIndex, SKTypeface? typeface)
    {
        const int width = 800;
        const int height = 600;
        var (top, bottom) = CategoryColors[categoryIndex % CategoryColors.Length];

        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        var canvas = surface.Canvas;

        // Background: a diagonal gradient between the two colors of the category
        using (var shader = SKShader.CreateLinearGradient(
            new SKPoint(0, 0), new SKPoint(width, height),
            new[] { SKColor.Parse(top), SKColor.Parse(bottom) }, SKShaderTileMode.Clamp))
        using (var background = new SKPaint { Shader = shader })
        {
            canvas.DrawRect(0, 0, width, height, background);
        }

        // Two soft circles, only for decoration
        using (var circle = new SKPaint { Color = new SKColor(255, 255, 255, 30), IsAntialias = true })
        {
            canvas.DrawCircle(width - 90, 90, 150, circle);
            canvas.DrawCircle(110, height - 70, 110, circle);
        }

        // The title, in white, split over at most three lines
        using var font = typeface != null ? new SKFont(typeface, 54) : new SKFont { Size = 54, Embolden = true };
        using var textPaint = new SKPaint { Color = SKColors.White, IsAntialias = true };

        var lines = WrapText(title, font, width - 140);
        const float lineHeight = 68f;
        var firstBaseline = (height - lines.Count * lineHeight) / 2 + 52;
        for (var i = 0; i < lines.Count; i++)
        {
            canvas.DrawText(lines[i], width / 2f, firstBaseline + i * lineHeight, SKTextAlign.Center, font, textPaint);
        }

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 85);
        File.WriteAllBytes(filePath, data.ToArray());
    }

    // Splits a text into lines that fit in maxWidth pixels (a word that is too long stays on its own line)
    private static List<string> WrapText(string text, SKFont font, float maxWidth)
    {
        var lines = new List<string>();
        var current = string.Empty;

        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            if (current.Length == 0 || font.MeasureText(candidate) <= maxWidth)
            {
                current = candidate;
            }
            else
            {
                lines.Add(current);
                current = word;
            }
        }

        if (current.Length > 0)
        {
            lines.Add(current);
        }

        return lines.Take(3).ToList();
    }
}

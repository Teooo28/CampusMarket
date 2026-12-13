# Campus Market

A second-hand marketplace for students, built by a two-person team with ASP.NET Core MVC (.NET 10), Entity Framework Core and SQL Server.

Sellers list items, an admin approves them, and buyers search, add to cart and reserve.

## Features

**Browsing**
- Catalogue of approved listings with search by title, filtering by category and condition, sorting (newest, price, rating) and pagination
- Listing pages with images, stock, seller and reviews

**Buyers**
- Cart and reservations (a guest who presses "add to cart" gets the item added after logging in)
- Favorites, with a "move to cart" action
- Star ratings and comments, one review per user per listing; sellers cannot review their own items
- Notifications when a reservation is confirmed or cancelled

**Sellers**
- Request the Seller role, then create, edit and delete listings
- New and edited listings wait for admin approval
- Confirm or cancel the reservations received
- Uploaded images are validated (max 5 MB) and resized to 800x600

**Admins**
- Approve or reject listings, with a reason on rejection
- Approve or reject seller requests
- Manage categories

## Technical highlights

- **No overselling:** reservations are created inside a database transaction, and stock is decreased with a single conditional `UPDATE` (`ExecuteUpdateAsync` with `Stock >= quantity`). Two buyers cannot both reserve the last item.
- **All or nothing:** if one item in the cart cannot be reserved, the whole operation is rolled back.
- **Safe state changes:** a reservation is confirmed or cancelled only if its current status still allows it.
- **Data integrity:** unique indexes prevent duplicate reviews, favorites and cart items.
- **Authorization:** ASP.NET Core Identity with the roles `Admin`, `User` and `Seller`; ownership is checked on the server.

## Tech stack

| Area | Technology |
|---|---|
| Web | ASP.NET Core MVC (.NET 10), Razor, Bootstrap |
| Data | Entity Framework Core (code-first migrations), SQL Server |
| Authentication | ASP.NET Core Identity |
| Images | SkiaSharp |
| Deployment | Docker, Docker Compose |

## Run with Docker (recommended)

Requires [Docker Desktop](https://www.docker.com/products/docker-desktop/).

1. Clone the repository and open a terminal in the project folder.
2. Create the environment file (it is ignored by Git):
   - PowerShell: `Copy-Item .env.example .env`
   - macOS / Linux: `cp .env.example .env`
3. Optionally edit `.env`. `SA_PASSWORD` must have at least 8 characters with upper and lower case, digits and symbols.
4. Start everything:
   ```
   docker compose up --build
   ```
5. Open <http://localhost:8080>.

The database, tables, roles and admin account are created on startup.

| Command | What it does |
|---|---|
| `docker compose down` | Stops and removes the containers, keeps the data |
| `docker compose down -v` | Also deletes the database and uploaded images |

## Run without Docker

Requires the .NET 10 SDK and SQL Server LocalDB (included with Visual Studio). Open the solution and press F5. The database is migrated automatically.

## Demo accounts

In Development, with `DemoData:Enabled` set to `true`, the app seeds 8 categories, 48 listings, reviews, reservations and these accounts (for local testing only):

| Account | Password | Role |
|---|---|---|
| `admin@campusmarket.local` | `Admin123!` (default, configurable) | Admin |
| `seller1@demo.test` to `seller4@demo.test` | `Demo123!` | Seller |
| `buyer1@demo.test` to `buyer8@demo.test` | `Demo123!` | User |

See [docs/demo-data.md](docs/demo-data.md) for details.

## Documentation

- [Database diagram](docs/er-diagram.md)
- [Project conventions](docs/CONVENTIONS.md)
- [Demo data](docs/demo-data.md)

## Team

Built in four Agile sprints, with a branch per task and pull requests.

- **Andra Teodora Aghirasimoae:** SQL Server setup, authentication and roles, seller requests, listing approval, search, filtering and sorting, cart and reservations
- **Ioana Margarint:** data models, category management, UI and layout, listings and catalogue, favorites, reviews, demo data and QA

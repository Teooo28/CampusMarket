# Campus Market

Student second-hand marketplace built with ASP.NET Core MVC (.NET 10), Entity Framework Core, SQL Server and ASP.NET Core Identity.

## Run with Docker (recommended)

Requirements: [Docker Desktop](https://www.docker.com/products/docker-desktop/) installed and running.

1. Clone the repository and open a terminal in the project folder.
2. Create your environment file from the example (it is ignored by Git):
   - PowerShell: `Copy-Item .env.example .env`
   - macOS / Linux: `cp .env.example .env`
3. (Optional) Edit `.env` to change the SQL Server password or the admin account.
   `SA_PASSWORD` must be strong (min. 8 characters, upper + lower case, digits, symbols).
4. Start everything:
   ```
   docker compose up --build
   ```
   The first run downloads the images and can take a few minutes.
5. Open <http://localhost:8080>.

The database and tables are created automatically on startup, together with the roles and the admin account.

Default admin account (from `.env.example`): `admin@campusmarket.local` / `Admin123!`

### Useful commands

| Command | What it does |
|---|---|
| `docker compose down` | Stops and removes the containers (data is kept in volumes) |
| `docker compose down -v` | Also deletes the volumes, i.e. the database starts empty next time |
| `docker compose up --build` | Rebuilds the app image after code changes and starts again |

## Run without Docker

Requirements: .NET 10 SDK and SQL Server LocalDB (included with Visual Studio).

1. Open the solution in Visual Studio and press F5 (the connection string in `appsettings.json` points to LocalDB).
2. The database is created and migrated automatically on startup.

## Project conventions

See [docs/CONVENTIONS.md](docs/CONVENTIONS.md).

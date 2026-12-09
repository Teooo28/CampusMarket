# Demo data

`Data/DemoDataSeeder.cs` creates test data at startup, so every feature can be shown without typing data by hand.

- It runs only in Development and only if `DemoData:Enabled` is `true` in `appsettings.Development.json`
  (Docker Compose also runs in Development). To turn it off, set it to `false`.
- It is safe to restart the app: if the demo listings already exist, nothing is added again.
- The random numbers use a fixed seed, so everybody gets the same data.
- Your own photos: put them in `Data/DemoAssets/Photos` with the listing number at the start of the name (`07.jpg`, `07-headphones.png`).
  The list of numbers and titles is in `Data/DemoAssets/Photos/README.txt`. A listing without your photo gets one of the pictures below.
- The pictures are saved in `wwwroot/uploads` (`demo-photo-01.jpg`, ...), which is not committed to Git. The seeder first tries to
  download a photo that matches each product (LoremFlickr, by a search word; it needs internet). If the internet is not reachable, or a
  download fails, it draws a colored card with the title instead (the font is `Data/DemoAssets/DejaVuSans-Bold.ttf`).
  The photos are random Creative Commons pictures found by the search word, so a few may not match perfectly; you can edit the listing and upload a better one.

## Accounts (password for all: `Demo123!`)

| Email | Role | Notes |
|---|---|---|
| `seller1@demo.test` ... `seller4@demo.test` | User + Seller | Own the listings; have Pending reservations (badge in the menu) |
| `buyer1@demo.test` ... `buyer8@demo.test` | User | Have favorites, reviews, reservations; `buyer1`..`buyer5` also have items in the cart |
| `requester1@demo.test`, `requester2@demo.test` | User | Seller request waiting for the admin |
| `admin@campusmarket.local` | Admin | Password from `appsettings.json` (`AdminUser`) |

`buyer8` has a rejected seller request.

## What is created

- 8 categories and 48 listings (most Approved, 3 Pending and 3 Rejected with a reason, a few out of stock)
- About 100 reviews (stars only, comment only or both), with the average rating calculated
- Favorites and cart items for the buyers
- About 30 reservations: Pending, Confirmed and Cancelled (the stock is adjusted)
- Seller requests: approved, pending and rejected
- Notifications for sellers and buyers (read and unread)

## Start again from zero

This also deletes the data you added by hand.

- Visual Studio (LocalDB): in Package Manager Console run `Drop-Database`, then start the app.
- Docker: run `docker compose down -v` (the `-v` also deletes the database and the pictures), then `docker compose up --build`.

The migrations and the demo data are created again at startup.

# Online Shop Backend

ASP.NET Core Web API (.NET 10) with SQLite, EF Core and JWT. Backend only.
Persian-first: IRR prices, Persian text normalization, Persian error messages.

## Features
- Accounts, roles (Admin, Customer), JWT with live validation
- Catalog: categories, items, Persian word search, filters, sorts, paging
- Cart and wishlist, stock reservation at checkout (72h)
- Fake payment gateway (initiate, callback), orders, cancel, expiry
- Ratings and comments (verified buyers), admin moderation and replies
- Admin panel endpoints: items, categories, orders, comments, ratings, users, reports

## Requirements
- .NET 10 SDK
- dotnet-ef tool: `dotnet tool install --global dotnet-ef`

## Setup
1. Clone the repo and open the `OnlineShop.Api` folder.
2. Set the secrets (never commit them):
   dotnet user-secrets init
   dotnet user-secrets set "Jwt:Key" "<random 32+ characters>"
   dotnet user-secrets set "Seed:AdminPassword" "<admin password>"
   (generate a key: `[Convert]::ToBase64String((1..48 | % {Get-Random -Max 256}))`)
3. Create the database:
   dotnet ef database update
4. Run:
   dotnet run
5. Open https://localhost:7140/swagger

In Development the app seeds one admin (`admin`), 4 categories and 6 sample items.

## Configuration
| Key | Meaning |
|---|---|
| ConnectionStrings:DefaultConnection | SQLite file |
| Jwt:Issuer, Audience, ExpiryDays | Token settings (Key is a secret) |
| Checkout:ReservationHours | Reservation and order life (default 72) |
| Checkout:ExpiryCheckMinutes | How often expired orders are cancelled |
| Cors:AllowedOrigins | Frontend origins |

## Testing
Use Swagger or the `.http` file. The full checklist is in `docs/TESTING.md`.
To reset data: `dotnet ef database drop`, `dotnet ef database update`, `dotnet run`.

## Project structure
Controllers, Data, DTOs, Entities, Helpers, Interfaces, Middleware, Migrations, Services.

## Documentation
- docs/BLUEPRINT.md (original plan) and docs/API.md (final endpoints)
- docs/RULES.md (business rules)

## Known limits (v1)
No refunds or returns, no email verification, no payment signature check on the
callback, no audit log, no rate limiting, no image upload (URLs only).
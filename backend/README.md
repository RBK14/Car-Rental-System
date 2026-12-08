# Car Rental System – Backend

REST API of the Car Rental System, built as a modular monolith on ASP.NET Core Minimal API.
For an overview of the whole project see the [root README](../README.md).

## Tech stack

- .NET 10, ASP.NET Core Minimal API
- EF Core + Npgsql, PostgreSQL 18 (snake_case naming via EFCore.NamingConventions)
- ASP.NET Core Identity with cookie authentication
- ErrorOr (result types), FluentValidation (request validation)
- OpenAPI + Scalar (API reference in Development)
- .NET Aspire (local environment only)
- Tests: xUnit, `Microsoft.AspNetCore.Mvc.Testing`, Testcontainers (PostgreSQL)

## Project structure

```
CarRental.slnx
src/
  CarRental.AppHost/          Aspire: PostgreSQL, pgAdmin and the API (local development only)
  CarRental.ServiceDefaults/  telemetry, health checks, resilience
  CarRental.Api/
    Modules/                  Reservations, Fleet, Catalog, Identity
    SharedKernel/             errors, HTTP helpers, paging, persistence, validation, time
    Infrastructure/           error handling, endpoint registration, OpenAPI,
                              persistence (DbContext, migrations, seeding), security
    openapi.json              API contract, regenerated on every build
tests/
  CarRental.UnitTests/        domain, validators, architecture rules
  CarRental.IntegrationTests/ endpoints against a real PostgreSQL (Testcontainers)
```

## Architecture

- **Modular monolith.** Modules are folders in the single `CarRental.Api` project. Each module has its own PostgreSQL
  schema and its own EF Core configurations. Modules talk to each other only through small public interfaces
  (for example `ICarAvailability`, `ICarCatalog`, `IPriceList`); architecture tests enforce the boundaries.
- **Rich domain model only in Reservations.** The `Reservation` entity owns the rental lifecycle (pay, cancel,
  issue, return, mark late, no-show, extend term, replace car, penalties) together with `PricePolicy`.
- **Plain CRUD elsewhere.** Each endpoint is its own class with a `Map(RouteGroupBuilder)` method and a handler that
  uses `AppDbContext` directly; there are no repositories, MediatR or CQRS handlers.
- **Payments** go through the `IPaymentGateway` port; the only adapter is `SimulatedPaymentGateway`.

The full set of rules and design decisions is in [AGENTS.md](AGENTS.md).

## Getting started

Requirements: [.NET SDK 10](https://dotnet.microsoft.com/download) and
[Docker Desktop](https://www.docker.com/products/docker-desktop/) (running).

1. Set the passwords in the AppHost user secrets (once, on each machine):

   ```bash
   cd backend
   dotnet user-secrets set "Parameters:postgres-password" "<password>" --project src/CarRental.AppHost
   dotnet user-secrets set "Parameters:admin-password" "<password>" --project src/CarRental.AppHost
   ```

   - `postgres-password` is stored in the database volume when the PostgreSQL container starts for the first time.
     Changing the secret later does not change the password of the existing database; delete the PostgreSQL
     container and its volume to apply a new one.
   - `admin-password` is the password of the first administrator (`admin@auto.local`). It must satisfy the password
     policy: at least 8 characters, an uppercase and a lowercase letter, a digit and a special character.

2. Run the AppHost:

   ```bash
   dotnet run --project src/CarRental.AppHost
   ```

   The console prints a link to the Aspire dashboard, which shows the API and pgAdmin URLs, logs and telemetry.
   The PostgreSQL and pgAdmin containers are persistent: they keep running after the AppHost stops, so later starts
   are faster.

The API listens on `http://localhost:5006` (and `https://localhost:7096`); the frontend dev server proxies to it.

## Configuration

Settings of `CarRental.Api` (`appsettings.json`, `appsettings.Development.json`, environment variables such as
`Seed__DemoData=false`):

| Setting | Default | Description |
|---|---|---|
| `Seed:DemoData` | `true` in Development | Adds demo data on top of the base data (see below). |
| `Seed:DemoPassword` | set in `appsettings.Development.json` | Password of every demo account. Without it, demo accounts and reservations are skipped and a warning is logged. |
| `Seed:AdminEmail` | `admin@auto.local` | E-mail of the first administrator. |
| `Seed:AdminPassword` | from AppHost secret `admin-password` | Password of the first administrator; without it no administrator is created. |
| `CarPhotos:StoragePath` | `media` (relative to the API project, ignored by Git) | Directory where car photos are stored and served from under `/media`. In production, point it to a mounted volume. |
| `CarPhotos:MaxSizeBytes` | `5242880` (5 MB) | Largest accepted photo file. |
| `BusinessCalendar:TimeZone` | `Europe/Warsaw` | IANA time zone used for business dates. |
| `ForwardedHeaders:KnownNetworks` | empty (loopback only) | Extra proxy networks (CIDR) whose `X-Forwarded-For`/`X-Forwarded-Proto` are trusted, e.g. the Docker network of a containerized Caddy. |

## Database and migrations

In Development the API applies pending migrations and runs the seeder on every start. Data that already exists is
skipped, so restarts are safe.

Elsewhere nothing happens on startup; the `migrate` command applies the migrations, runs the seeder (with the same
`Seed` settings) and exits:

```bash
dotnet CarRental.Api.dll migrate
```

Adding a migration (from `backend/`):

```bash
dotnet ef migrations add <Name> --project src/CarRental.Api --output-dir Infrastructure/Persistence/Migrations
```

## Seed and demo data

**Base data** (always seeded): roles, the administrator account, categories, makes, models, equipment
and 24 cars.

**Demo data** (`Seed:DemoData = true`, the default in Development) adds:

- car photos (one per car, from `Infrastructure/Persistence/Seeding/Photos`),
- car statuses: two cars in service and one retired from the fleet, with status history,
- demo accounts (table below),
- reservations in every status, including overdue rentals and conflicts.

All demo accounts share the password from `Seed:DemoPassword` in `src/CarRental.Api/appsettings.Development.json`.

| E-mail | Role | Scenario |
|---|---|---|
| `pracownik1@auto.local` | Staff | Anna Nowicka, staff account (car handovers and returns, conflicts) |
| `pracownik2@auto.local` | Staff | Piotr Zieliński, second staff account |
| `jan.kowalski@auto.local` | Customer | Regular customer with many reservations: completed (also after a late return with a paid penalty), in progress, cancelled, no-show, upcoming |
| `maria.nowak@auto.local` | Customer | No reservations |
| `tomasz.wisniewski@auto.local` | Customer | Outstanding balance: extension surcharge and penalty, late return of a Mazda MX-5 |
| `katarzyna.wojcik@auto.local` | Customer | A no-show; a confirmed reservation ready to be marked as a no-show |
| `marek.kaminski@auto.local` | Customer | Two reservations cancelled by the customer (before and after payment); conflict on DX 103AA; late return of DX 101AA |
| `ewa.lewandowska@auto.local` | Customer | Account without a phone number; overdue rental not yet marked as late, unpaid reservation past its pick-up time, reservation cancelled by staff |
| `pawel.dabrowski@auto.local` | Customer | Account locked by an administrator; signing in fails with `Identity.AccountLocked` |
| `zofia.szymanska@auto.local` | Customer | Several active reservations, including one for DX 101AA waiting for the car to be returned |

Notable scenarios:

- **Conflicts** (`GET /api/staff/conflicts`, four items):
  - DX 122AA (Mazda MX-5): an overdue rental blocks Katarzyna Wójcik's confirmed reservation. Type
    `BlockingRental`, no replacement car, because it is the only Premium car with a manual gearbox.
  - DX 101AA (Toyota Yaris): an overdue rental blocks Zofia Szymańska's reservation. Type `BlockingRental`,
    replacement cars are available.
  - DX 120AA (Ford Focus): car in service, status `Unavailable` with the reason "Przegląd i wymiana hamulców".
    Type `CarUnavailable`.
  - DX 103AA (Skoda Fabia): car retired from the fleet. Type `CarRetired`.
- DX 110AA is `Unavailable` ("Naprawa blacharska po kolizji") but has no conflicting reservations.
- DX 118AA: a reservation where staff replaced the car with DX 117AA (Fiat 500), recorded in its history.
- A reservation with a daily rate frozen at 379 PLN despite a later price list change.
- Rentals extended after a late return, with a penalty and a surcharge (paid and unpaid).

### Resetting demo data

Dates are computed relative to the moment of seeding (start of the current business day in
`BusinessCalendar:TimeZone`) and do not move afterwards: after a few days reservations become overdue and the
conflicts stop matching the description. Demo data is added only when the reservations table is empty, so a restart
does not refresh it. To recreate it:

1. Delete the PostgreSQL container, then the `car-rental-postgres-data` volume (Docker Desktop → Volumes, or
   `docker volume rm car-rental-postgres-data`).
2. Optionally delete the photo directory `src/CarRental.Api/media` (default `CarPhotos:StoragePath`); photos are
   written again after the reset.
3. Start the AppHost; the database is filled from scratch.

## Container image

The API is packaged by the .NET SDK (`-t:PublishContainer`), without a Dockerfile: base image
`mcr.microsoft.com/dotnet/aspnet:10.0`, non-root user `app`, port `8080`. The image goes to
`ghcr.io/rbk14/car-rental-api` (settings in `CarRental.Api.csproj`). Build and push from `backend/`:

```bash
docker login ghcr.io -u RBK14          # token with write:packages
dotnet publish src/CarRental.Api -c Release -t:PublishContainer -p:ContainerImageTags=v1.0.0
```

Add `-p:ContainerRegistry=` to load the image into the local Docker instead of pushing it. The image contains only
the API; the frontend is built separately (`npm run build` in `web/`) and served by the reverse proxy, which forwards
`/api` and `/media` to the API.

## API documentation

In Development the API serves:

- the OpenAPI document at `/openapi/v1.json`,
- the Scalar API reference at `/scalar` (also linked from the Aspire dashboard). Sign in with
  `POST /api/auth/login` in Scalar and the session cookie is sent with later requests.

The build regenerates [`src/CarRental.Api/openapi.json`](src/CarRental.Api/openapi.json). Commit it together with
API changes: CI fails when it is out of date, and the frontend generates its API client from it.

## Tests and code quality

Run from `backend/`:

```bash
dotnet format CarRental.slnx --verify-no-changes   # dotnet format CarRental.slnx fixes formatting
dotnet build CarRental.slnx
dotnet test CarRental.slnx
```

- Integration tests start PostgreSQL in a container (Testcontainers), so Docker must be running.
- Compiler and analyzer warnings are treated as errors.
- Code style rules are in [`.editorconfig`](.editorconfig).

## Photo credits

Demo car photos come from [Wikimedia Commons](https://commons.wikimedia.org/) (CC BY-SA 4.0) and were resized.
Authors, titles, licenses and source links are in
[`CREDITS.md`](src/CarRental.Api/Infrastructure/Persistence/Seeding/Photos/CREDITS.md).

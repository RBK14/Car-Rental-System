# Car Rental System

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![Angular 22](https://img.shields.io/badge/Angular-22-DD0031)

A web application for booking and running a car rental business. Customers browse the fleet, book and pay for
rentals; staff hand cars over, take them back and resolve conflicts; administrators manage the fleet, pricing and
user accounts.

## Features

- **Guests:** public car catalog with filters, featured cars, price preview for a chosen rental period, sign-up.
- **Customers:** booking a car, (simulated) payment, list and details of own reservations, cancellation, profile
  and outstanding balances.
- **Staff:** dashboard, reservation management, car handover and return protocols, term extensions, late returns
  and no-shows with penalties, conflict detection and replacement cars, customer directory.
- **Administrators:** everything staff can do, plus fleet management (cars, photos, statuses, makes, models,
  equipment), categories and daily rates, staff accounts, roles and account locking.

## Tech stack

| Area | Technologies |
|---|---|
| Backend | .NET 10, ASP.NET Core Minimal API (modular monolith), EF Core, PostgreSQL 18, ASP.NET Core Identity (cookie auth) |
| Frontend | Angular 22 (SPA), Angular CDK, Transloco, API client generated with Orval, Vitest |
| Local environment | .NET Aspire (PostgreSQL, pgAdmin, API), Docker |
| CI | GitHub Actions |

## Repository structure

```
backend/     .NET solution: API, Aspire AppHost, unit and integration tests   → backend/README.md
web/         Angular application                                             → web/README.md
.github/     CI workflow
```

## Quick start

**Prerequisites:** [.NET SDK 10](https://dotnet.microsoft.com/download),
[Node.js](https://nodejs.org/) `^22.22.3`, `^24.15.0` or `>=26`,
[Docker Desktop](https://www.docker.com/products/docker-desktop/) (running).

1. Set the local secrets (once per machine):

   ```bash
   cd backend
   dotnet user-secrets set "Parameters:postgres-password" "<password>" --project src/CarRental.AppHost
   dotnet user-secrets set "Parameters:admin-password" "<password>" --project src/CarRental.AppHost
   ```

2. Start the backend (PostgreSQL, pgAdmin and the API through Aspire):

   ```bash
   dotnet run --project backend/src/CarRental.AppHost
   ```

3. Start the frontend in a second terminal:

   ```bash
   cd web
   npm install
   npm start
   ```

4. Open `http://localhost:4200`.

In Development the database is migrated and filled with demo data on startup. Demo accounts, configuration and
the reset procedure are described in the [backend README](backend/README.md#seed-and-demo-data).

## Documentation

- [Backend README](backend/README.md): setup, configuration, demo data, API docs, tests
- [Frontend README](web/README.md): setup, scripts, project structure, API client, tests
- [DEPLOYMENT.md](DEPLOYMENT.md): deployment to a VM with Docker Compose, Caddy, Azure PostgreSQL and Key Vault
- [backend/AGENTS.md](backend/AGENTS.md): backend architecture and coding rules
- [web/AGENTS.md](web/AGENTS.md): frontend architecture and coding rules
- API reference: Scalar at `/scalar` on the running API (Development); contract in
  [`backend/src/CarRental.Api/openapi.json`](backend/src/CarRental.Api/openapi.json)

## CI

[`.github/workflows/ci.yml`](.github/workflows/ci.yml) runs on every pull request to `main` and on pushes to `main`,
with two parallel jobs:

- **backend:** formatting check, build, check that `openapi.json` is up to date, tests;
- **web:** `npm ci`, check that the generated API client is up to date, lint, formatting check, tests, build.

Both jobs must pass before a pull request can be merged.

## License

This project is licensed under the [MIT License](LICENSE).

The car photos used as demo data come from [Wikimedia Commons](https://commons.wikimedia.org/) and are licensed under
CC BY-SA 4.0, not MIT. Authors and sources are listed in
[`CREDITS.md`](backend/src/CarRental.Api/Infrastructure/Persistence/Seeding/Photos/CREDITS.md).

# AGENTS.md — Car Rental System backend

Guidelines for AI agents (and humans) working on the code in `backend/`. The source of truth for design decisions is the
Notion documentation ("Architektura i decyzje techniczne", "Reguły biznesowe", "Wymagania niefunkcjonalne", "Audyt
spójności dokumentacji — rejestr decyzji"). This file summarizes the decisions that are hard to infer from the code
alone. When the code and this file disagree, check Notion and ask instead of guessing.

## Stack and structure

- .NET 10 (LTS), ASP.NET Core Minimal API, EF Core + Npgsql, PostgreSQL 18, Aspire (local development only).
- Libraries: ErrorOr, FluentValidation, ASP.NET Core Identity, Scalar (API reference in Development),
  EFCore.NamingConventions (snake_case in the database).
- Tests: xUnit, `Microsoft.AspNetCore.Mvc.Testing`, Testcontainers (PostgreSQL).
- Monorepo: `backend/` and `web/` (Angular 22). The frontend generates its API client with Orval from
  `backend/src/CarRental.Api/openapi.json`.

```
backend/CarRental.slnx
  src/CarRental.AppHost/          Aspire: PostgreSQL, pgAdmin, API (dev only)
  src/CarRental.ServiceDefaults/  telemetry, health checks
  src/CarRental.Api/
    Modules/{Reservations,Fleet,Catalog,Identity}/
    SharedKernel/                 Errors, Http, Paging, Persistence, Validation, Domain
    Infrastructure/               ErrorHandling, Http (ApiEndpoints), OpenApi,
                                  Persistence (AppDbContext, migrations, seeding),
                                  Security (AuthPolicy, Identity cookie setup)
  tests/CarRental.UnitTests/
  tests/CarRental.IntegrationTests/
```

## Commands

Run from `backend/`. Docker must be running (Aspire and Testcontainers).

```bash
dotnet run --project src/CarRental.AppHost          # local environment
dotnet format CarRental.slnx                        # fix formatting
dotnet format CarRental.slnx --verify-no-changes    # what CI checks
dotnet build CarRental.slnx                         # regenerates src/CarRental.Api/openapi.json
dotnet test CarRental.slnx
dotnet ef migrations add <Name> --project src/CarRental.Api --output-dir Infrastructure/Persistence/Migrations
```

A change is ready for a PR when formatting reports no changes, the build has no warnings, tests pass and the
regenerated `openapi.json` is committed.

## Architecture

**Modular monolith.** Modules are folders in the single `CarRental.Api` project: Reservations, Fleet, Catalog,
Identity. Each module has its own PostgreSQL schema (`FleetSchema.Name`, `ReservationsSchema.Name`, …) and its own EF
configurations.

- **Rich domain model only in Reservations**: the `Reservation` entity (Pay, Cancel, Issue, Return, MarkLate,
  MarkNoShow, ExtendTerm, ReplaceCar, AddPenalty) and `PricePolicy`. State-dependent business rules live in the domain.
- **Other modules are plain CRUD on `AppDbContext`**: no repositories, no MediatR, no CQRS handlers. Each endpoint is
  its own `internal static` class with a `Map(RouteGroupBuilder)` method and a private handler that injects
  `AppDbContext` (and other services) directly. A `*Endpoints` class in the feature folder is only the list of
  `X.Map(group)` calls. Do not introduce `IEndpoint`, assembly scanning or automatic registration — route groups with
  authorization policies stay in `ApiEndpoints.cs`.
- **Ports only where implementations really vary**: `IPaymentGateway` (adapter `SimulatedPaymentGateway`) and the
  clock. Get the current time from an injected `TimeProvider`, never from `DateTime.Now`/`DateTimeOffset.UtcNow`
  (testability).
- Do not add speculative abstractions.

### Module folder layout

```
Modules/<Module>/
  <Module>Errors.cs, I<Port>.cs + implementation, DependencyInjection.cs   # module surface
  Domain/       entities, enums and rules used by more than one feature
  Persistence/  EF configurations + <Module>Schema
  <Feature>/    one class per endpoint, requests, responses, validators,
                helpers used only by that feature
```

- If something is used by more than one feature or by a module port, put it in `Domain/` (or the module root for ports).
  Otherwise keep it in the feature folder.
- Feature folders are flat. Files that belong to one endpoint share its name as a prefix
  (`ListCars.cs`, `ListCarsQuery.cs`, `ListCarsQueryValidator.cs`). Do not add a subfolder per endpoint (namespace
  clashes with the class name under `dotnet_style_namespace_match_folder`).
- CRUD modules name feature folders after the resource in the plural (`Cars`, `Categories`, `Users`). Reservations
  groups by use case (`Booking/`, `Payments/`, `Management/`, `Handover/`, …).
- Do not rename body request or response types without updating `web/` in the same PR — their names appear in
  `openapi.json` and in Orval-generated clients. Query types with `[AsParameters]` may be renamed freely.

### Module boundaries

- Everything is `internal`. Modules talk only through a module's public interfaces and never read another module's
  tables.
- An interface lives in the root folder of the providing module and is registered in
  `Modules/<Module>/DependencyInjection.cs`.
- Names describe the responsibility, without `Query`/`Command` suffixes. Reads start with `Get`/`Find`/`List`
  (e.g. `FindAvailableCars`), changes are verbs (e.g. `MarkUnavailable`).
- Agreed interfaces (provider → consumer):
  - `IPriceList`: Catalog → Fleet (categories with daily rates; untracked `IQueryable` for joins, filters and sorts),
  - `ICarCatalog`: Fleet → Catalog, Reservations (cars with mileage and unavailable reason, makes, categories, rates,
    equipment; car counts per category; read only),
  - `ICarUsage`: Fleet → Reservations (car set Unavailable with reason "Service" after a return when
    `requiresService` is set; record mileage after a return),
  - `IFleetSummary`: Fleet → Reservations (number of non-retired cars in each current status for the dashboard; the
    same numbers as `GET /api/staff/cars/summary`. The current status combines the stored and the derived status in
    `FleetCarStatuses.Resolve`, also used for `currentStatus` in the staff car list and details),
  - `ICarAvailability`: Reservations → Catalog (cars free in a period),
  - `IRentalStatus`: Reservations → Fleet (`GetAsync(carIds)` — derived Reserved / Rented / Late return. "Today" is the
    business day computed by the server in the `BusinessCalendar:TimeZone` zone (default `Europe/Warsaw`), never sent
    by the client. Reserved = pending/confirmed with `start_at <` end of today and `end_at > now`; Rented = Car issued
    with `end_at > now`; Late return = blocking rental, which differs from the reservation status `LateReturn`: it also
    covers an overdue Car issued that staff have not marked late),
  - `ICustomerReservations`: Reservations → Identity (a customer's reservations, counters, outstanding balance;
    `GetStatsAsync(customerIds)` — number of reservations in any status, the creation time of the latest one and the
    outstanding balance, for the staff customer list; `FindCustomerIdsWithBalance()` — composable ids for the
    `hasBalance` filter. Outstanding balance = sum of positive balances of Car issued, Late return and Completed
    reservations (`Domain/ReservationBalances`), the same rule as the dashboard's outstanding balances),
  - `ICustomerDirectory`: Identity → Reservations (customer ids matching a search phrase; contact details for staff lists and details).
- Boundary rules are enforced by ArchUnitNET tests in `tests/CarRental.UnitTests/Architecture/`:
  - a type in module X may use from module Y only types in Y's root namespace (ports and DTOs) and enums from
    `Y.Domain`; types in `X.Persistence` may also reference `Y.Domain` entities for foreign-key mappings,
  - `Modules.Reservations.Domain` does not depend on Infrastructure or ASP.NET Core,
  - `SharedKernel` does not depend on Modules or Infrastructure,
  - a guard test keeps the hardcoded module list in sync with namespaces in the assembly.

## API

- All routes are mapped in `Infrastructure/Http/ApiEndpoints.cs`:
  - `/api/auth` — sign-up, sign-in, sign-out, `me`,
  - `/api/staff/...` — group with the `AuthPolicy.Staff` policy (Staff and Admin),
  - `/api/admin/...` — group with the `AuthPolicy.Admin` policy,
  - public/customer endpoints — separate groups under `/api`.
  Always add back-office endpoints as a sub-group of `staff`/`admin` so they inherit authorization.
- Every endpoint declares `.WithName(...)`, `.Produces<T>(...)`, `.ProducesErrors(Errors.X.Y, ...)` for every possible
  business error, and `.WithValidation<TRequest>()` when it has a request/query with a validator. This feeds
  `openapi.json`.
- Lists: `PagedResult<T>` (`items`, `page`, `pageSize`, `totalCount`); parameters `page` (from 1), `pageSize`
  (default 20, max 100), `sort` (minus = descending, e.g. `sort=-startAt`, comma-separated fields), filters as named
  parameters. Sort fields only from a `SortMap<T>` whitelist; offset paging (`ToPagedAsync`).
- Reads: `AsNoTracking()` and projection to the needed columns (never load password hashes etc.).
- JSON in camelCase. Endpoints with a body accept JSON only. No CORS.
- An API contract change and the matching change in `web/` go into the same PR.

## Error handling

- Return errors anticipated by business rules as `ErrorOr<T>`. Exceptions are for unexpected situations only (bugs) —
  they end as 500 with a `traceId`, details go to the logs (`GlobalExceptionHandler`).
- Error catalogue: `internal static partial class Errors` in `SharedKernel/Errors.cs`; each module adds a nested class
  in its own file (`Modules/Identity/IdentityErrors.cs` → `Errors.Identity`). Code = `Module.Name`
  (e.g. `Reservations.Overlap`). Descriptions are in English, for developers; the frontend translates by `code`.
- `ErrorType` → HTTP: Validation 400, Unauthorized 401, Forbidden 403, NotFound 404, Conflict 409, everything else 500.
  With several errors, the first one decides the status and `code` unless all are validation errors. Convert results
  with `ToResult(...)` / `ToProblem()` (`SharedKernel/Http`).
- Responses are ProblemDetails (RFC 9457) with a `code` field. Validation: `ValidationProblemDetails`,
  `code = Validation.Failed`, messages in `errors`, per-field codes in `codes`
  (e.g. `codes.endAt = ["Reservations.InvalidEndAt"]`), field names in camelCase.
- A missing record, including someone else's reservation, is `NotFound` (404) — never reveal that a resource exists
  (no 403).
- FluentValidation validators check **data shape only**; a rule points to a catalogue error via
  `.WithError(Errors.X.Y)`. Rules that depend on database state stay in the domain/endpoint.

### Saving changes

- Use `AppDbContext.TrySaveChangesAsync(DatabaseErrorMap)` where the database rejecting a write is an expected business
  situation; the map selects the error by constraint name, SQLSTATE or an `xmin` conflict. This applies to entities with
  `xmin` (`Reservation`, `Car`), business constraints (`ex_reservations_car_period` → `Reservations.Overlap`, composite
  FK → `Reservations.InvalidReplacementCar`) and user-entered unique values (`23505`, e.g. registration number,
  dictionary names). Maps are `static readonly` next to the operation (the same constraint can mean different things in
  different operations).
- Use plain `SaveChangesAsync` where a database error means a bug, and in seeding.
- Multi-step operations: a transaction inside `Database.CreateExecutionStrategy().ExecuteAsync(...)`, with a cleared
  change tracker on every attempt and a commit only on success (pattern in `UserChanges.InTransactionAsync`).
- Operations must be safe to retry (WN-10): repeating "Pay" at a zero balance returns 200 and does nothing; repeating a
  state change must never produce a second successful operation.

## Security

- ASP.NET Core Identity + cookie (`HttpOnly`, `Secure`, `SameSite=Strict`), 14 days with `SlidingExpiration`.
  No JWT, no OpenIddict, no custom password crypto.
- Password: at least 8 characters with an uppercase letter, a lowercase letter, a digit and a special character.
  Lockout: 5 failed attempts → 5 minutes.
- Roles `Customer`, `Staff`, `Admin`; the Staff policy also accepts Admin. Public sign-up creates customers only; staff
  accounts are created by an administrator; the first admin comes from seeding.
- No antiforgery tokens in the MVP — protection comes from `SameSite=Strict` + a single domain + JSON-only bodies + no
  CORS. Do not add CORS or relax `SameSite` without adding XSRF tokens.
- Check data ownership (e.g. a customer's reservation) **in the server-side query**; Angular guards are UX only.
- A role change or account lock renews the security stamp (ends sessions). Unlocking clears both an administrator's
  lock and a temporary lockout with the failed sign-in count; it ends no sessions, so the stamp stays. Admins cannot
  modify their own account.
- `PUT /api/auth/me` lets any signed-in user correct their first name, last name and phone number with the
  registration rules; the e-mail (the user name) never changes.
- Minimal personal data (GDPR): first name, last name, phone, e-mail in `ApplicationUser`. Do not store driving
  licence, date of birth or address.
- `UseForwardedHeaders` is the first middleware (headers trusted from loopback only — Caddy). Data Protection keys are
  persisted in the database.

## Data model

- Keys are `bigint identity` (including `IdentityUser<long>`). Database names are snake_case.
- Time: `timestamptz` in UTC (`DateTimeOffset`), displayed in Europe/Warsaw by the frontend. Money: `numeric(10,2)`,
  PLN, `decimal`. Statuses: `text` + `CHECK`.
- The schema is in BCNF; do not introduce redundancy without a decision. Documented exceptions in `reservations`:
  `category_id` + `transmission` (RB-28 guarantee, kept consistent by the composite FK
  `(car_id, category_id, transmission)` → `cars`) and the generated columns `period` (`tstzrange [)`), `days`,
  `total_price` — PostgreSQL computes them, never write them from code.
- Consistency is enforced by the database: `EXCLUDE USING gist (car_id WITH =, period WITH &&)` for active statuses
  (Pending payment, Confirmed, Car issued, Late return), `CHECK (end_at > start_at)`, `UNIQUE (reservation_id, kind)` in
  `handover_protocols`, `UNIQUE` on `payments (reservation_id, paid_at)`, `car_status_history (car_id, changed_at)`,
  `reservation_history (reservation_id, changed_at)`, `users (NormalizedEmail)`.
- Constraints EF cannot express (EXCLUDE, generated columns, CHECK) are added as SQL in migrations; their tests belong
  in the integration tests (`ReservationConstraintsTests`, `ReservationGeneratedColumnsTests`).
- Dictionaries instead of free text/lists: `makes` → `models` (a car references `model_id`), `equipment` +
  `car_equipment` (N:M).
- Car status stored in the database: only Available, Unavailable (optional reason, e.g. service) and Retired. Reserved,
  Rented and Late return are **derived from reservations** — never store them in `cars`.
- `reservation_history`: one row = one operation (`event`: Created, Paid, Cancelled, Issued, Returned, MarkedLate,
  MarkedNoShow, CarReplaced, TermExtended), explicit columns (`old_car_id`, `new_car_id`, `old_end_at`, `new_end_at`,
  `penalty_*`, `from_status`, `to_status`) required by a `CHECK` depending on `event`; no `jsonb`.
- Payments are 1:N, without a payer column (the reservation owner pays). Balance =
  `total_price + penalty_amount − Σ payments`.
- Reservation number comes from a sequence, format `R-2026-000123`. Optimistic concurrency via `xmin`.
- A car photo is a file on a volume; the database stores only its path.

## Reservation business rules (summary)

Statuses: Pending payment → Confirmed → Car issued → Completed. Alternatives: → Cancelled (from Pending payment /
Confirmed, before issue), Confirmed → No-show, Car issued ⇄ Late return (back only via term extension), Late return →
Completed. Final states: Cancelled, No-show, Completed. "Paid" is not a status.

- RB-06/07: price = category daily rate × number of started 24 h periods (min. 1); the rate is stored in the
  reservation and does not change when the price list changes.
- RB-04: availability is rechecked in the creating transaction; Pending payment already blocks the period.
- RB-14/20: a successful simulated payment automatically sets Confirmed; "Pay" settles the balance and is idempotent.
- RB-21/23/24: no reservation expiry, no payment refund on cancellation, no automatic charges.
- RB-08/22: a customer cancels only their own reservation before issue; staff/admin also only before issue.
- RB-16: No-show at the earliest one hour after the planned start; Late return set manually after the return deadline.
- RB-17/28: before issue, staff may replace the car only with a free car of the same category and transmission (price
  unchanged). Term extension only in Late return, at the reservation's rate with an optional manual penalty and reason;
  it returns the reservation to Car issued (RB-31). Shortening the term and changing the stored rate are not allowed.
  Repeated extensions accumulate `penalty_amount`; `penalty_reason` keeps the latest reason (earlier reasons stay in
  history). The new end must also be later than now (`ExtendedEndInPast`).
- RB-26/27: status sets live in `Domain/ReservationStatuses` (`Active` = the `EXCLUDE` set, `BeforeIssue`, `InRental`);
  do not repeat status lists in queries. Two rules:
  - **Rental in progress** (RB-26, `InRental`: Car issued or Late return, regardless of the term) refuses issue of
    another reservation of the car (`Reservations.CarStillRented`).
  - **Blocking rental** (RB-27, `BlockingRentals.BlocksCar`) — Late return, or Car issued with `end_at <= now` (overdue,
    not yet marked late). It refuses creating a reservation and replacing the car (`Reservations.CarStillRented`) and
    makes later reservations of the car conflicts; replacement-car suggestions exclude blocked cars.
  - `Reservations.CarUnavailable` means only a car staff set Unavailable/Retired, or a category/transmission change
    during booking.
  - `GET /api/staff/conflicts` lists pending/confirmed reservations that cannot get their car, with `kind`:
    `BlockingRental` (with `blockingRental`), `CarUnavailable` (with `unavailableReason`) or `CarRetired`. A reservation
    matching several kinds appears once, as `BlockingRental`. Changing a car's status is allowed with reservations;
    they show up as conflicts.
- RB-30: a rental can be completed with a non-zero balance (the outstanding amount is visible in the API).
- RB-19: every state change of a reservation and its car is transactional and records the initiator and time in history.
- RB-18: an administrator has all staff rights plus the price list (rates per category), dictionaries, accounts and
  roles.
- Staff dashboard (`GET /api/staff/dashboard`): optional `limit` (default 10) for short lists; "today" is the server's
  business day (`BusinessCalendar`, setting `BusinessCalendar:TimeZone`, validated at startup). Sections: today's
  pickups (pending/confirmed with `start_at` today), today's returns (issued/late with `end_at` today), active rentals, fleet snapshot (non-retired cars; priority
  Late return → Rented → Unavailable → Reserved → Available; `inService` counts Unavailable with reason "Service"), and
  attention (late returns, conflicts, pending payments, outstanding balances). Counts:
  `GET /api/staff/reservations/counts` uses the same search/term filters as the list. Upcoming reservations of a car:
  `GET /api/staff/cars/{id}/upcoming-reservations`. Staff reservation details expose `car.mileage`. Return accepts
  `requiresService` and marks the car Unavailable with reason "Service" through `ICarUsage` (no new DB column).

Out of MVP scope (do not implement without a decision): multiple locations, add-on services, category upgrades,
deposits/mileage limits, e-mails and notifications, PDF/CSV, e-mail confirmation, reservations created by staff, rate
change history.

## Tests

- **Unit** (`CarRental.UnitTests`): Reservations domain, validators, SharedKernel helpers, architecture rules
  (`Architecture/`). The folder structure mirrors `src` (`Modules/<Module>/...`, `SharedKernel/...`).
- **Integration** (`CarRental.IntegrationTests`): endpoints through `WebApplicationFactory` (`CarRentalApiFactory`) on
  a real PostgreSQL from Testcontainers; database constraints, error mapping, authorization. Sign test users in through
  the login endpoint (`TestUsers`, `TestAccounts`).
- Every new endpoint: a happy-path test, an authorization test (401/403) and a test for each error in `ProducesErrors`.
- Architecture tests (ArchUnitNET): module boundaries, Reservations.Domain independence, SharedKernel independence —
  see Module boundaries above.

## Code style

- `TreatWarningsAsErrors`, `AnalysisLevel=latest-recommended`, `Nullable` enabled — the code must build without
  warnings.
- Rules in `backend/.editorconfig`; LF line endings; usings: System first, groups separated by a blank line.
- Code, XML comments and error messages in English. Comments explain why, not what.
- Types are `internal sealed` by default; DTOs are `record`s. `ArgumentNullException.ThrowIfNull` in public extension
  methods.

## Workflow

- One branch per parent Scrum task: `feature/CRS-<id>-<slug>`.
- Commits: `<description in English, imperative mood, lowercase>`,
  e.g. `add staff customer search and details`.
- A commit is a single short subject line with no body and no detailed explanation.
- Commits and PR descriptions carry no AI attribution: no `Co-Authored-By: Claude`, "Generated with Claude Code" or
  similar lines.
- PRs target `main`; merging requires green CI (`backend`, `web`). Direct pushes to `main` are blocked. There is no code
  review — CI is the only gate, so tests are mandatory.
- Open decisions (Notion, section 10): index list.

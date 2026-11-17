# Car Rental System

Wypożyczalnia samochodów: aplikacja webowa do rezerwacji i obsługi wynajmu samochodów.

- **Backend:** .NET 10, ASP.NET Core Minimal API (modularny monolit), PostgreSQL 18
- **Frontend:** Angular 22 (SPA)
- **Lokalne środowisko:** Aspire (PostgreSQL, pgAdmin, API)

## Struktura repozytorium

```
backend/
  CarRental.slnx
  src/
    CarRental.AppHost/          # Aspire: lokalne uruchamianie PostgreSQL, pgAdmin i API
    CarRental.ServiceDefaults/  # Telemetria, health checki, odporność
    CarRental.Api/              # API: Modules/{Reservations,Fleet,Catalog,Identity}, SharedKernel, Infrastructure
  tests/
    CarRental.UnitTests/
    CarRental.IntegrationTests/
web/                            # Aplikacja Angular
```

## Wymagania

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) `^22.22.3`, `^24.15.0` lub `>=26`
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (kontenery PostgreSQL i pgAdmin)

## Pierwsze uruchomienie

1. Ustaw hasła w user secrets AppHost (jednorazowo, każdy lokalnie u siebie):

   ```bash
   cd backend
   dotnet user-secrets set "Parameters:postgres-password" "<hasło>" --project src/CarRental.AppHost
   dotnet user-secrets set "Parameters:admin-password" "<hasło>" --project src/CarRental.AppHost
   ```

   Hasło do PostgreSQL jest zapisywane w wolumenie bazy przy pierwszym starcie kontenera. Późniejsza zmiana sekretu nie zmienia hasła w istniejącej bazie; trzeba wtedy usunąć kontener i wolumen PostgreSQL w Docker Desktop.

   `admin-password` to hasło pierwszego administratora (`admin@carrental.local`). Musi spełniać politykę haseł: co najmniej 8 znaków, wielka i mała litera, cyfra oraz znak specjalny.

   W środowisku Development API przy starcie stosuje migracje i wypełnia pustą bazę danymi startowymi: role, konto administratora, kategorie, marki, modele, wyposażenie i kilkanaście aut. Dane, które już istnieją, są pomijane.

   Zdjęcia aut są zapisywane w katalogu z ustawienia `CarPhotos:StoragePath` (domyślnie `backend/src/CarRental.Api/media`, pominięty w Git) i serwowane pod `/media`. Limit rozmiaru pliku to `CarPhotos:MaxSizeBytes` (domyślnie 5 MB). Na produkcji ścieżka powinna wskazywać zamontowany wolumen.

2. Zainstaluj zależności frontendu:

   ```bash
   cd web
   npm install
   ```

## Uruchamianie lokalne

**Backend** (PostgreSQL, pgAdmin i API przez Aspire; Docker musi być uruchomiony):

```bash
dotnet run --project backend/src/CarRental.AppHost
```

Link do dashboardu Aspire pojawi się w konsoli. W dashboardzie są adresy API i pgAdmin, logi oraz telemetria. Kontenery PostgreSQL i pgAdmin są trwałe: nie zatrzymują się po zamknięciu AppHost, więc kolejne uruchomienia są szybsze.

**Frontend** (osobno, w drugim terminalu):

```bash
cd web
npm start
```

Aplikacja działa pod `http://localhost:4200`. Zapytania do `/api` dev server przekazuje do API pod `http://localhost:5006` (`web/proxy.conf.json`).

## Testy i jakość kodu

**Backend:**

```bash
cd backend
dotnet format --verify-no-changes   # dotnet format poprawia formatowanie
dotnet build
dotnet test
```

Testy integracyjne uruchamiają PostgreSQL w kontenerze (Testcontainers), więc Docker musi działać. Ostrzeżenia kompilatora i analizatorów są traktowane jak błędy. Reguły stylu kodu są w `backend/.editorconfig`.

**Frontend:**

```bash
cd web
npm run lint
npm run format:check   # npm run format poprawia formatowanie
npm test
npm run build
```

Wszystkie pliki tekstowe mają końce linii LF, także na Windowsie (`.gitattributes`, `end_of_line = lf`).

## CI

Workflow `.github/workflows/ci.yml` uruchamia się przy każdym pull requeście do `main` i po pushu do `main`. Ma dwa równoległe joby:

- **backend:** `dotnet format --verify-no-changes`, build i testy,
- **web:** `npm ci`, lint, sprawdzenie formatowania, testy i build.

## Konwencje pracy

- **Gałęzie:** jedna gałąź na zadanie nadrzędne z tablicy Scrum, `feature/CRS-<id>-<slug>`, np. `feature/CRS-15-repo-setup`.
- **Commity:** `CRS-<id taska>: opis`, gdzie id to numer podzadania. Opis po angielsku, w trybie rozkazującym z małej litery, np. `CRS-33: add test projects and solution file`.
- **Pull requesty:** do `main`. Scalenie wymaga zielonego CI (`backend` i `web`). Bezpośredni push do `main` jest zablokowany.

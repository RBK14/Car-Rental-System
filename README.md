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

   `admin-password` to hasło pierwszego administratora (`admin@auto.local`). Musi spełniać politykę haseł: co najmniej 8 znaków, wielka i mała litera, cyfra oraz znak specjalny.

   W środowisku Development API przy starcie stosuje migracje i wypełnia bazę danymi startowymi: role, konto administratora, kategorie, marki, modele, wyposażenie i 24 auta. Dane, które już istnieją, są pomijane, więc seeder działa przy każdym starcie. Ponadto, gdy włączone są dane demonstracyjne (`Seed:DemoData`), dodawane są zdjęcia, statusy aut, konta i rezerwacje, opisane poniżej.

   Zdjęcia aut są zapisywane w katalogu z ustawienia `CarPhotos:StoragePath` (domyślnie `backend/src/CarRental.Api/media`, pominięty w Git) i serwowane pod `/media`. Limit rozmiaru pliku to `CarPhotos:MaxSizeBytes` (domyślnie 5 MB). Na produkcji ścieżka powinna wskazywać zamontowany wolumen.

2. Zainstaluj zależności frontendu:

   ```bash
   cd web
   npm install
   ```

## Dane demonstracyjne

Ustawienie `Seed:DemoData` (w `backend/src/CarRental.Api/appsettings.Development.json` ustawione na `true`) dodaje do danych startowych:

- zdjęcia aut (po jednym na samochód, z katalogu `Seeding/Photos`),
- statusy aut: dwa auta w serwisie i jedno wycofane z floty, z historią zmian,
- konta demonstracyjne (tabela poniżej),
- rezerwacje we wszystkich statusach, w tym przeterminowane wynajmy i konflikty.

Wyłączenie: `Seed:DemoData` ustawione na `false` (albo zmienna środowiskowa `Seed__DemoData=false`) zostawia same dane startowe. Dane demonstracyjne działają tylko w środowisku Development.

Hasło wszystkich kont demonstracyjnych jest w `Seed:DemoPassword` w tym samym pliku `appsettings.Development.json`. Bez tego hasła seeder pomija konta i rezerwacje i zapisuje ostrzeżenie w logu.

| E-mail | Rola | Scenariusz |
|---|---|---|
| `pracownik1@auto.local` | Pracownik | Anna Nowicka, konto pracownika (wydania i zwroty aut, konflikty) |
| `pracownik2@auto.local` | Pracownik | Piotr Zieliński, konto drugiego pracownika |
| `jan.kowalski@auto.local` | Klient | Stały klient z wieloma rezerwacjami: zakończone (także po spóźnieniu i z opłaconą karą), w trakcie, anulowana, niestawienie się, przyszłe |
| `maria.nowak@auto.local` | Klient | Bez żadnej rezerwacji |
| `tomasz.wisniewski@auto.local` | Klient | Zaległość: dopłata za przedłużenie i kara, spóźniony zwrot Mazdy MX-5 |
| `katarzyna.wojcik@auto.local` | Klient | Niestawienie się po odbiór; potwierdzona rezerwacja gotowa do oznaczenia jako niestawienie się |
| `marek.kaminski@auto.local` | Klient | Dwie rezerwacje anulowane przez klienta (przed płatnością i po niej); konflikt DX 103AA; spóźniony zwrot DX 101AA |
| `ewa.lewandowska@auto.local` | Klient | Konto bez numeru telefonu; wynajem po terminie bez oznaczenia, nieopłacona rezerwacja po terminie odbioru, rezerwacja anulowana przez pracownika |
| `pawel.dabrowski@auto.local` | Klient | Konto zablokowane przez administratora; logowanie kończy się błędem `Identity.AccountLocked` |
| `zofia.szymanska@auto.local` | Klient | Wiele aktywnych rezerwacji, w tym rezerwacja DX 101AA, która czeka na zwrot auta |

Najciekawsze scenariusze:

- **Konflikty** (`GET /api/staff/conflicts`, cztery pozycje):
  - DX 122AA (Mazda MX-5): najem po terminie blokuje potwierdzoną rezerwację Katarzyny Wójcik. Typ `BlockingRental`, brak auta zastępczego, bo to jedyne auto kategorii Premium z manualną skrzynią.
  - DX 101AA (Toyota Yaris): najem po terminie blokuje rezerwację Zofii Szymańskiej. Typ `BlockingRental`, są auta zastępcze.
  - DX 120AA (Ford Focus): auto w serwisie, status `Unavailable` z powodem „Przegląd i wymiana hamulców”. Typ `CarUnavailable`.
  - DX 103AA (Skoda Fabia): auto wycofane z floty. Typ `CarRetired`.
- DX 110AA ma status `Unavailable` („Naprawa blacharska po kolizji”), ale nie ma rezerwacji w konflikcie.
- DX 118AA: rezerwacja, w której pracownik zmienił auto na DX 117AA (Fiat 500), z zapisem zmiany w historii.
- Rezerwacja z zamrożoną stawką 379 zł za dobę, mimo późniejszej zmiany cennika.
- Wynajmy z przedłużeniem po spóźnieniu, z karą i dopłatą (opłacone i nieopłacone).

**Daty są liczone względem chwili zasiewania** (od początku bieżącego dnia biznesowego w `BusinessCalendar:TimeZone`). Dane same się nie przesuwają: po kilku dniach rezerwacje będą przeterminowane, a konflikty nieaktualne. Dane demonstracyjne są dodawane tylko wtedy, gdy tabela rezerwacji jest pusta, więc zwykły restart ich nie odświeży. Aby je odtworzyć, usuń kontener PostgreSQL, a potem wolumen `car-rental-postgres-data` (w Docker Desktop w zakładce Volumes albo poleceniem `docker volume rm car-rental-postgres-data`). Opcjonalnie usuń też katalog zdjęć `backend/src/CarRental.Api/media` (domyślne `CarPhotos:StoragePath`), bo po resecie zdjęcia zostaną zapisane od nowa. Przy następnym starcie API dane wypełnią się od nowa.

Zdjęcia pochodzą z [Wikimedia Commons](https://commons.wikimedia.org/). Zostały przeskalowane. Autorzy, tytuły, licencje (CC BY-SA 4.0) i linki do źródeł są w pliku `backend/src/CarRental.Api/Infrastructure/Persistence/Seeding/Photos/CREDITS.md`.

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

Aplikacja działa pod `http://localhost:4200`. Zapytania do `/api` i `/media` (zdjęcia aut) dev server przekazuje do API pod `http://localhost:5006` (`web/proxy.conf.json`).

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

- **Gałęzie:** jedna gałąź na zadanie nadrzędne z tablicy Scrum, `feature/CRS-<id_zadania>-<slug>`, np. `feature/CRS-15-repo-setup`.
- **Commity:** `opis`, tylko krótki opis, w trybie rozkazującym z małej litery, np. `add test projects and solution file`.
- **Pull requesty:** do `main`. Scalenie wymaga zielonego CI (`backend` i `web`). Bezpośredni push do `main` jest zablokowany.

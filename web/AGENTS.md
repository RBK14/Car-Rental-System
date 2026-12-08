# AGENTS.md – frontend (Angular)

Stałe zasady pracy nad aplikacją `web/` dla ludzi i asystentów AI. Plik opisuje zasady, a nie stan projektu: nie wymaga
zmian przy dodawaniu funkcji. Bieżący zakres prac i kolejność są w [`.plan/`](.plan/README.md), opis repozytorium i CI
w [`../README.md`](../README.md), a uruchamianie backendu w [`../backend/README.md`](../backend/README.md).

Gdy zasada odwołuje się do mechanizmu, którego jeszcze nie ma w kodzie, zbuduj go zgodnie z zasadą, zamiast ją obchodzić.

## Kontekst

- SPA wypożyczalni samochodów: część publiczna i klient, panel pracownika (`Staff`) i panel administratora (`Admin`
  dziedziczy uprawnienia `Staff`).
- Backend: .NET Minimal API pod `/api`, sesja w cookie. Kontrakt API: `../backend/src/CarRental.Api/openapi.json`.
- Wymagania: makiety w Figmie i dokumentacja w Notion (reguły biznesowe `RB-xx`, wymagania niefunkcjonalne `WN-xx`).
  Implementując regułę, odwołaj się do jej identyfikatora w kodzie lub w PR.

## Weryfikacja

Skrypty są w `package.json`. Przed oddaniem zmiany muszą przejść `lint`, `format:check`, `test` i `build`, tak jak w CI.

## Architektura

```
src/
  app/
    core/        singletony aplikacji: konfiguracja, http, obsługa błędów, i18n, sesja, layouty
    shared/
      ui/        komponenty prezentacyjne z Design Systemu
      util/      kod bez stanu: typy, funkcje, pipe'y, helpery
    features/<feature>/
      <feature>.routes.ts
      data-access/   store'y, fasady API, mappery DTO → model
      pages/         komponenty tras (kontenery)
      ui/            komponenty prezentacyjne feature'a
      models/        typy domenowe frontu
    api/         kod generowany z kontraktu API – nie edytuj ręcznie
  i18n/          pliki tłumaczeń
  mocks/         mocki API dla testów
  testing/       helpery testów
```

Granice importów (pilnuje ich ESLint, nie wyłączaj reguł):

- `shared` nie importuje `core` ani `features`. `core` nie importuje `features`.
- Feature nie importuje innego feature'a. Wspólny kod przenieś do `shared`.
- Komponenty (`pages`, `ui`, `shared/ui`) nie używają `HttpClient` ani kodu z `api/`. Dostęp do API jest wyłącznie w
  `data-access`.
- Kod aplikacji nie importuje mocków. Wolno to tylko testom.
- Między obszarami importuj przez aliasy z `tsconfig.json`, wewnątrz obszaru ścieżkami względnymi.

## Angular

- Używaj aktualnych API Angulara, nie przestarzałych:
  - komponenty standalone z domyślną strategią `OnPush` (nie ustawiaj `Eager`), aplikacja zoneless,
  - `input()`, `output()`, `model()`, `inject()`, `host: {}`,
  - natywny control flow (`@if`, `@for` z `track`, `@switch`, `@let`), bindowanie `[class.x]` i `[style.x]` zamiast
    `ngClass` i `ngStyle`,
  - `@defer` dla ciężkich sekcji poniżej pierwszego ekranu, `NgOptimizedImage` dla zdjęć.
- Pola używane tylko w szablonie są `protected`, a pola niezmieniane – `readonly`.
- W szablonach tylko proste wyrażenia; wartości pochodne jako `computed()`.
- TypeScript w trybie `strict` (domyślnym od TypeScript 6, nie wyłączaj go ani jego flag). Bez `any`, także
  niejawnego. Nieznany typ to `unknown` z zawężeniem.

## Routing

- Aplikacja ma cztery obszary ładowane leniwie: `public` (katalog, logowanie, rejestracja, regulamin), `client`
  (rezerwacja i konto klienta), `staff` (panel pracownika) i `admin` (panel administratora). Każdy feature ma własny
  `<feature>.routes.ts` ładowany przez `loadChildren` lub `loadComponent`.
- Dostęp do obszaru pilnują funkcyjne guardy oparte na stanie sesji i roli (`Customer`, `Staff`, `Admin`; `Admin`
  przechodzi przez guard `Staff`). Guardy służą wygodzie; uprawnienia sprawdza backend.
- Parametry tras i query params trafiają do komponentów przez `withComponentInputBinding()`.

## Stan i dane

- Stan w signals: prywatne `signal()`, na zewnątrz `computed()` lub `asReadonly()`.
- Store feature'a jest providowany na trasie, nie globalnie. Globalny jest tylko stan sesji.
- Odczyty przez zasoby sterowane parametrami: funkcje `httpResource` generowane przez Orval (`retrievalClient: 'both'`)
  albo `rxResource()` z metodą wygenerowanego serwisu. Bez ręcznie sklejanych adresów URL. Mutacje to metody store'a
  wołające wygenerowany serwis, a po sukcesie następuje przeładowanie zasobu, nie ręczna edycja danych w pamięci.
- RxJS tylko tam, gdzie daje wartość (debounce, łączenie strumieni). Subskrypcje kończ przez `takeUntilDestroyed()`
  albo zastąp je `toSignal()`.
- **Logika biznesowa należy do backendu.** Front nie liczy cen, dostępności ani dozwolonych przejść statusów, tylko
  wyświetla to, co zwraca API. Walidacja na froncie służy wygodzie; źródłem prawdy są błędy z serwera.
- Filtry, sortowanie i paginacja list są w query params.
- Edycja zasobu z polem `version` zawsze je odsyła. Konflikt (409) daje komunikat i przeładowanie danych.

## API

- Kod aplikacji woła API wyłącznie przez klientów generowanych z kontraktu i zawsze rozmawia z prawdziwym backendem,
  także w trybie dev. Brakujący endpoint to zadanie dla backendu, nie mock w aplikacji. Po zmianie `openapi.json`
  regeneruj klienta (`npm run api:generate`). Konwencje:
  - prefiksy według roli: `/api/auth` (sesja i konto), `/api/catalog` (publiczny katalog, bez logowania),
    `/api/reservations` (rezerwacje i płatności zalogowanego klienta), `/api/staff` (pracownik i administrator),
    `/api/admin` (tylko administrator, m.in. kategorie, stawki, słowniki, konta),
  - paging `page` (od 1), `pageSize` (domyślnie 20, maks. 100), `sort` (minus oznacza malejąco, np. `-startAt`) →
    `{ items, page, pageSize, totalCount }`,
  - błędy jako ProblemDetails z `code`.
- DTO nie wychodzą poza `data-access`. Mappery zamieniają je na modele frontu.
- Konfiguracja zależna od builda pochodzi z `environment` (alias `@env`), nie z rozproszonych stałych.
- Mocki API służą tylko testom (MSW w Vitest) i oddają kształty i kody błędów z `openapi.json`. Narzędzia
  deweloperskie nie trafiają do builda produkcyjnego.

## Obsługa błędów

- Interceptor zamienia każdą nieudaną odpowiedź API na `ApiError` (`status`, `code`, kody per pole) i sam obsługuje
  tylko to, czego żaden ekran nie obsłuży lepiej: 401 (logowanie z powrotem), 403 (brak dostępu), brak połączenia i
  5xx (komunikat). Żądanie, dla którego 401 jest zwykłą odpowiedzią, wyłącza przekierowanie tokenem
  `REDIRECT_ON_UNAUTHORIZED`.
- Błędy 400, 404 i 409 obsługuje wywołujący. Błędy walidacji nakładaj na formularz przez `applyServerErrors`.
- Użytkownik widzi tekst kodu błędu (`ErrorMessages`), nigdy `detail` ani komunikat techniczny.
- Nieobsłużone błędy trafiają do globalnego `ErrorHandler`. Nie połykaj błędów po cichu.

## Teksty i i18n

- **Wszystkie teksty widoczne dla użytkownika są w `src/i18n/pl.json`** i nigdzie indziej. Dotyczy to treści,
  etykiet, placeholderów, `aria-label`, tytułów tras, komunikatów błędów, toastów i dialogów. Zmiana tekstu to zmiana
  wyłącznie w tym pliku.
- Biblioteka: Transloco. W szablonach dyrektywa strukturalna (`*transloco="let t"`) lub pipe `transloco`, w kodzie
  `translateSignal()` lub `TranslocoService.translate()`.
- Klucze są po angielsku i odzwierciedlają strukturę aplikacji: `<feature>.<ekran lub komponent>.<element>`, np.
  `account.login.submit`. Teksty wspólne trzymaj w `common.*`, nazwy statusów i enumów w `enums.<Typ>.<Wartość>`.
- Tytuł trasy (`title`) to klucz tłumaczenia.
- Komunikaty kodów błędów API są pod `errors.<kod>` (np. `errors.Identity.EmailTaken`). Każdy nowy kod błędu z
  backendu dostaje tekst.
- Interpolacja parametrów (`{{ count }}`) zamiast sklejania tekstów w kodzie.
- `npm run i18n:find` wykrywa klucze użyte w kodzie, a brakujące w pliku tłumaczeń. Klucze `errors.*` są używane
  dynamicznie, więc narzędzie pokazuje je jako „extra” – to oczekiwane.
- Formaty liczb, dat i kwot przez pipe'y Angulara (`LOCALE_ID` `pl`, waluta PLN), nie ręcznie.
- API zwraca czas w UTC. Daty i godziny zawsze prezentuj w strefie `Europe/Warsaw`, niezależnie od strefy
  przeglądarki, przez wspólny mechanizm w `shared/util` (pipe lub provider). Pola daty i godziny w formularzach też
  dotyczą tej strefy.

## Formularze

- Typowane Reactive Forms (`NonNullableFormBuilder`). Bez template-driven forms.
- Przycisk wysyłki ma stan ładowania i jest zablokowany podczas żądania. Operacje, których nie wolno powtórzyć
  (płatność), są idempotentne.
- Dane, których backend nie potrzebuje, nie są zbierane ani wysyłane. Płatność testowa to sam przycisk „Zapłać”, bez
  formularza karty.

## UI i dostępność

- Ekrany składaj z komponentów Design Systemu (`shared/ui`, podgląd wszystkich wariantów pod `/_ds` w dev). Nowy
  wariant wizualny dodaj do komponentu zamiast stylować go lokalnie.
- Komponent na natywnym elemencie (`button`, `a`) ma selektor atrybutowy w kebab-case, np. `button[app-button]`, żeby
  element zachował swoją semantykę.
- Style tylko przez tokeny (CSS custom properties). Bez wartości „z ręki” i bez `::ng-deep`.
- Zgodność z WCAG:
  - każda kontrolka ma etykietę,
  - błędy są powiązane z polem (`aria-describedby`, `aria-invalid`),
  - widoczny `:focus-visible`,
  - pełna obsługa klawiaturą,
  - dialogi z pułapką focusa.
    Reguły dostępności w ESLint muszą przechodzić.
- Każdy ekran obsługuje stany: ładowanie, pusty, błąd i brak uprawnień.

## Nazewnictwo

- Pliki w `kebab-case` zgodnie ze style guide Angulara:
  - komponenty bez sufiksu (`car-card.ts`, `car-card.html`, `car-card.scss`; klasa `CarCard`),
  - pozostałe pliki z rolą po myślniku (`reservations-store.ts`, `reservations-api.ts`, `auth-guard.ts`,
    `error-interceptor.ts`),
  - trasy w `*.routes.ts`.
- Selektory z prefiksem `app-`.
- Kod, identyfikatory, klucze tłumaczeń i komentarze po angielsku. Ścieżki tras po polsku (widoczne w pasku adresu).

## Testy

- Vitest:
  - serwisy i store'y przez `provideHttpClientTesting()` i `HttpTestingController`,
  - komponenty przez zachowanie widoczne dla użytkownika (role, etykiety), nie szczegóły implementacji: Testing
    Library (`@testing-library/angular`, `user-event`) z matcherami `jest-dom`.
- Testy z tekstami używają prawdziwego pliku tłumaczeń (helpery w `src/testing`).
- Każda zmiana zachowania ma test. Krytyczne ścieżki użytkownika mają testy e2e.

## Git

- Gałąź `feature/CRS-<id>-<slug>`, commity `CRS-<id>: opis` po angielsku, w trybie rozkazującym, z małej litery.
- Commit to jedna krótka linia tytułu, bez treści (body) i bez dłuższych wyjaśnień. Zmiana bez zadania w Scrumie
  ma gałąź i commity bez numeru `CRS-<id>`.
- Commity i opisy PR nie mają adnotacji o AI: żadnego `Co-Authored-By: Claude`, „Generated with Claude Code” ani
  podobnych.
- PR do `main` wymaga zielonego CI. Kod generowany commituj tylko jako wynik generatora, nigdy edytowany ręcznie.

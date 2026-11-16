# Etap 0: Fundament

**Zadanie:** CRS-25 · gałąź `feature/CRS-25-angular-app-skeleton`

**Status:** zrealizowany (16.11.2026). Odstępstwa od pierwotnego planu opisuje sekcja „Realizacja” na końcu.

**Cel:** wspólna struktura, konwencje i infrastruktura techniczna, na których powstaną wszystkie kolejne etapy.
**Zależności:** brak. **API:** nie dotyczy. **Praca:** sekwencyjna, jeden PR (lub dwa), zanim zespół się rozdzieli.

## Zakres

### 0.1 Porządki w scaffoldzie

- [x] Usunąć placeholder z `app.html` i `app.scss`. `App` zawiera tylko `<router-outlet />`.
- [x] `index.html`: `lang="pl"`, tytuł aplikacji.
- [x] Schematics: bez zmian. W Angularze 22 `OnPush` jest domyślną strategią, a schematy komponentu już mają `scss` i
      testy (patrz „Realizacja”).
- [x] Zostawić aplikację zoneless (scaffold nie ma `provideZoneChangeDetection` ani `zone.js`). Reguła jest w
      `web/AGENTS.md`.
- [x] `strictTemplates: true` w `angularCompilerOptions`.

### 0.2 Struktura katalogów i aliasy

```
src/
  app/
    core/            # singletony aplikacji
      config/        # AppPaths, AppTitleStrategy
      i18n/          # provideI18n, loader tłumaczeń
      http/          # interceptory
      error/         # GlobalErrorHandler, ErrorNotifier
      auth/          # etap 3
      layout/        # etap 3
    shared/
      ui/            # komponenty prezentacyjne z Design Systemu (etap 2)
      util/          # czyste funkcje i typy: http (ApiError), errors (komunikaty), forms (applyServerErrors)
    features/
      public/        # strona główna, katalog, szczegóły auta
      booking/       # proces rezerwacji
      account/       # logowanie, rejestracja, moje rezerwacje
      staff/         # panel pracownika
      admin/         # panel administratora
    api/             # GENEROWANE przez Orval (nie edytować, poza lintem)
  environments/      # environment.ts, environment.development.ts
  i18n/              # pl.json – wszystkie teksty UI
  testing/           # helpery testów (np. provideI18nTesting)
  mocks/             # MSW: handlery, fixture'y, symulacja reguł (etap 1)
  styles/            # tokeny, reset, typografia, utility (etap 2)
```

Katalogi bez kodu (`features/*`, `core/auth`, `core/layout`, `shared/ui`) powstają w swoich etapach. Puste katalogi z
`.gitkeep` nie są potrzebne.

Każdy feature ma wewnętrzny podział:

```
features/<nazwa>/
  <nazwa>.routes.ts
  data-access/      # store'y (signals) + fasady API + mappery DTO → model
  pages/            # komponenty tras (kontenery): wstrzykują store, przekazują dane do ui
  ui/               # komponenty prezentacyjne specyficzne dla feature'a
  models/           # typy domenowe frontu (nie DTO)
```

- [x] Aliasy w `tsconfig.json`: `@core/*`, `@shared/*`, `@features/*`, `@api/*`, `@mocks/*`, `@env`.
- [x] Granice warstw w ESLint przez `no-restricted-imports` (bez dodatkowych pluginów), z pominięciem `*.spec.ts`:
  - `shared/**` nie importuje `core` ani `features`,
  - `core/**` nie importuje `features`,
  - `features/**` nie importuje `@features/*` (wewnątrz feature'a importy względne),
  - `features/*/pages/**`, `features/*/ui/**` i `shared/ui/**` nie importują `@api/*` ani `@angular/common/http`,
  - kod aplikacji nie importuje `@mocks/*`.

### 0.3 Konfiguracja aplikacji

- [x] `src/environments/environment.ts` i `environment.development.ts` (`fileReplacements` w konfiguracji
      `development`) z polami `production`, `mocks` i `apiBaseUrl: '/api'`. Typ w `environment-config.ts`.
- [x] `app.config.ts`:
  - `provideRouter(routes, withComponentInputBinding(), withViewTransitions(), withInMemoryScrolling(...))`
  - `provideHttpClient(withFetch(), withInterceptors([credentialsInterceptor, errorInterceptor]))`
  - `LOCALE_ID = 'pl'` + `registerLocaleData(localePl)`, `DEFAULT_CURRENCY_CODE = 'PLN'`
  - `TitleStrategy` → `AppTitleStrategy`, `ErrorHandler` → `GlobalErrorHandler`
- [x] Strategia tytułów: „<tytuł trasy> | Wypożyczalnia samochodów”, a trasy bez tytułu dostają samą nazwę.
- [ ] `provideAppInitializer` dla bootstrapu sesji: przeniesione do etapu 3 (bez `AuthStore` byłby pusty).

### 0.4 HTTP i błędy

- [x] `core/http/credentials-interceptor.ts`: `withCredentials: true` dla żądań do API (`isApiRequest`).
- [x] `shared/util/http/api-error.ts`: `ProblemDetails` zgodny z backendem (`code`, a dla walidacji `codes` i `errors`
      per pole) oraz klasa `ApiError` (`status`, `code`, `detail`, `fieldCodes`, `isValidation`).
- [x] `core/http/error-interceptor.ts`: `HttpErrorResponse` → `ApiError`. 401 przekierowuje na
      `/logowanie?returnUrl=…` (wyłączane przez `REDIRECT_ON_UNAUTHORIZED`), 403 na `/brak-dostepu`, brak połączenia i
      5xx idą do `ErrorNotifier`. 400, 404 i 409 obsługuje wywołujący. Czyszczenie sesji przy 401 dojdzie w etapie 3.
- [x] `core/error/global-error-handler.ts`: loguje błąd i pokazuje ogólny komunikat, nie dubluje komunikatów
      interceptora.
- [x] `core/error/error-notifier.ts`: abstrakcja komunikatów błędów. Do etapu 2 pisze do konsoli, potem zastąpią ją
      toasty.
- [x] `shared/util/forms/apply-server-errors.ts`: nakłada kody pól na kontrolki (`errors.server`), także zagnieżdżone
      (`driver.firstName`), i zwraca kody bez pasującego pola.
- [x] `shared/util/errors/error-messages.ts`: serwis `ErrorMessages` – tekst kodu błędu z `errors.<kod>` w `pl.json`
      (`Identity.*`, `Paging.*`, kody klienta), dla nieznanych kodów tekst ogólny.

### 0.4a i18n (dodane po przeglądzie)

- [x] Transloco (`@jsverse/transloco`): wszystkie teksty UI w `src/i18n/pl.json`. Plik jest importowany dynamicznie,
      więc trafia do osobnego chunka z hashem (brak nieaktualnych tekstów z cache po wdrożeniu), i ładowany przed
      pierwszym renderem (`provideAppInitializer`).
- [x] Tytuły tras to klucze tłumaczeń (`AppTitleStrategy`), nazwa aplikacji w `app.name`.
- [x] `@jsverse/transloco-keys-manager`: `npm run i18n:find` (brakujące klucze) i `npm run i18n:extract`.
- [x] Helper testów `provideI18nTesting()` (`@testing/i18n`) z prawdziwym `pl.json`.

### 0.5 Konwencje kodu

Spisane jako stałe zasady w [`web/AGENTS.md`](../AGENTS.md).

## Testy

- [x] Testy jednostkowe (26, Vitest): `ApiError`, `ErrorMessages`, `applyServerErrors`, `credentialsInterceptor`,
      `errorInterceptor` (400/409, 401 z opt-outem, 403, 5xx, brak połączenia, żądania spoza API),
      `GlobalErrorHandler`, `AppTitleStrategy`, `App`.
- [x] `lint`, `format:check`, `test` i `build` przechodzą.

## Definition of Done

- [x] Pusta aplikacja buduje się z routerem, interceptorami, locale `pl` i konfiguracją environment.
- [x] Reguły granic w ESLint działają (sprawdzone celowymi błędnymi importami).
- [x] Stałe zasady spisane w `web/AGENTS.md`.

## Realizacja: zmiany względem pierwotnego planu

- **OnPush bez konfiguracji:** w Angularze 22 `OnPush` jest domyślne (`ChangeDetectionStrategy.Eager` to opt-out), a
  schemat komponentu CLI ma już `changeDetection: OnPush`. Zmiana `angular.json` nie była potrzebna.
- **Nazewnictwo plików** zgodne ze style guide Angulara 20+ i scaffoldem (`app.ts`): komponenty bez sufiksu, pozostałe
  pliki z rolą po myślniku (`error-interceptor.ts`, `reservations-store.ts`). Nazwy z kropką (`*.store.ts`) w planach
  kolejnych etapów czytaj według tej konwencji.
- **`ApiError` zamiast `ApiProblem`:** wyjątek z kodem i polami zamiast samego typu. Leży w `shared/util/http`, bo
  używa go też `applyServerErrors` (`shared` nie może importować `core`).
- **Strefa czasowa:** `DatePipe` nie obsługuje nazw stref IANA (`Europe/Warsaw`), więc daty wyświetlamy w strefie
  przeglądarki.
- **Lokalnie Node 24.11** jest poniżej minimum Angular CLI (`^24.15.0`). CI używa Node 26. Lokalnie trzeba
  zaktualizować Node.

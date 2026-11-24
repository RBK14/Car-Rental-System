# Etap 3: Layouty, routing i auth

**Zadanie:** CRS-25 (3.1–3.3, 3.5) · gałąź `feature/CRS-25-angular-app-skeleton`; CRS-27 (3.4 logowanie i rejestracja) · gałąź `feature/CRS-27-public-search-account`

**Status:** zrealizowany w CRS-25 poza sekcją 3.4 (logowanie i rejestracja – CRS-27). Odstępstwa: sekcja
„Realizacja” na końcu.

**Cel:** szkielet nawigacji całej aplikacji i pierwszy przepływ na prawdziwym API (logowanie i rejestracja). Etap
weryfikuje cookie, proxy, interceptory i obsługę błędów.
**Zależności:** etapy 1 i 2. **API:** gotowe (`/api/auth/*`).

## Ekrany

| Ekran                 | Figma node | Trasa          |
| --------------------- | ---------- | -------------- |
| Klient 09 Logowanie   | `26:1684`  | `/logowanie`   |
| Klient 10 Rejestracja | `26:1775`  | `/rejestracja` |

## Zakres

### 3.1 Mapa tras

```
/                         PublicLayout   → features/public  (strona główna, /samochody, /samochody/:id)
/rezerwacja/...           PublicLayout   → features/booking  [authGuard]
/konto/rezerwacje[/:id]   PublicLayout   → features/account  [authGuard]
/logowanie, /rejestracja  AuthLayout     → features/account  [guestOnlyGuard]
/panel/...                PanelLayout    → features/staff    [authGuard, roleGuard('Staff')]
/panel/admin/...          PanelLayout    → features/admin    [roleGuard('Admin')]
/brak-dostepu, **         PublicLayout   → strony błędów 403 i 404
```

- [x] Każdy feature ma `*.routes.ts` ładowany przez `loadChildren`, strony przez `loadComponent`.
- [x] Parametry tras i query params trafiają do komponentów przez `input()` (`withComponentInputBinding`).
- [x] Rola Admin dziedziczy uprawnienia Staff (WN-05, RB-18). `roleGuard('Staff')` przepuszcza Admina.
- [x] Trasy panelu pod `/panel`, a sidebar pokazuje pozycje admina tylko dla roli Admin.

### 3.2 Layouty (`core/layout/`)

- [x] `PublicLayout`: `app-navbar` (Guest/User, linki „Samochody”, „Moje rezerwacje”, menu z wylogowaniem i linkiem do
      panelu dla Staff/Admin) + `<router-outlet>` + `app-footer`.
- [x] `AuthLayout`: panel marki (lewa kolumna z makiety) + formularz.
- [x] `PanelLayout`: `app-sidebar` (pozycje zależne od roli) + `app-topbar` (użytkownik, wylogowanie) + treść.
- [x] Link „Przejdź do treści” (skip link) w każdym layoucie, `main` z `id` i focusem po nawigacji.

### 3.3 Sesja (`core/auth/`)

- [x] `AuthApi`: fasada na wygenerowanym serwisie Auth (`register`, `login`, `logout`, `me`).
- [x] `AuthStore` (`providedIn: 'root'`):
  - `user = signal<CurrentUser | null>`, `status: 'unknown' | 'authenticated' | 'anonymous'`,
  - `isAuthenticated`, `roles`, `hasRole(role)` jako `computed`,
  - `login()`, `register()`, `logout()`, `refresh()`.
- [x] `provideAppInitializer(() => inject(AuthStore).refresh())`: `GET /api/auth/me` przy starcie. 401 oznacza stan
      anonimowy, nie błąd.
- [x] Guardy funkcyjne: `authGuard` (przekierowanie na `/logowanie?returnUrl=`), `guestOnlyGuard`, `roleGuard(role)`.
- [x] Interceptor 401 z etapu 0 współpracuje z `AuthStore` (czyści sesję) i nie zapętla się na `/api/auth/me`.

### 3.4 Logowanie i rejestracja (CRS-27)

- [ ] Formularze typowane (`NonNullableFormBuilder`). Walidatory frontu odwzorowują reguły backendu (e-mail, polityka
      haseł: min. 8 znaków, wielka i mała litera, cyfra, znak specjalny), ale źródłem prawdy są błędy z serwera
      (`applyServerErrors`).
- [ ] Rejestracja: imię, nazwisko, e-mail, telefon, hasło, powtórz hasło (walidator grupy), zgoda (checkbox wymagany).
- [ ] Po zalogowaniu przekierowanie na `returnUrl` lub domyślnie: klient na `/`, Staff i Admin na `/panel`.
- [ ] Obsługa błędów: złe dane, konto zablokowane (lockout), e-mail zajęty. Komunikaty z kodów błędów.
- [ ] Bez „Zapomniałeś hasła?”, „Kontynuuj jako gość” i „Zapamiętaj mnie” z makiety: e-maile są poza MVP, rezerwacja
      wymaga konta (WF-05), a sesja jest zawsze trwała (14 dni z przesuwanym wygaśnięciem). Podpowiedź hasła zgodna z
      polityką (8 znaków, wielka i mała litera, cyfra, znak specjalny).
- [ ] Przycisk submit z `loading`, zablokowany podczas żądania.

### 3.5 Strony błędów

- [x] 404 (`**`), 403 (`/brak-dostepu`), ogólny błąd sieci (komponent z ponowieniem).

## Do zweryfikowania na prawdziwym API

- Cookie sesji ma `Secure` i `SameSite=Strict`. Sprawdzić, że przez dev proxy (`http://localhost:4200`) przeglądarka je
  zapisuje i odsyła, także w Firefoksie i Safari. Jeśli nie, uruchomić `ng serve --ssl` albo wystawić backend przez
  HTTPS w proxy.
- Wylogowanie i zmiana roli lub blokada konta przez admina: sesja kończy się po `SecurityStampValidationInterval`, a
  front reaguje na 401.

## Testy

- [x] `AuthStore`: refresh (200 i 401), login, logout (`HttpTestingController`).
- [x] Guardy: dostęp anonimowy, Customer, Staff i Admin.
- [ ] Strona logowania: walidacja, błąd z serwera, przekierowanie (Testing Library + MSW).

## Definition of Done

- Rejestracja, logowanie, wylogowanie i odświeżenie strony z zachowaną sesją działają na prawdziwym backendzie.
- Nawigacja między layoutami, guardy ról i strony 403 i 404 działają.

## Realizacja: zmiany względem pierwotnego planu

- **Mapa tras:** `app.routes.ts` trzyma layouty i guardy, ekrany są w `*.routes.ts` feature'ów. Ekrany innych zadań to
  na razie `PlaceholderPage` z tytułem trasy i numerem zadania (`data.task`), więc każdą trasę z guardem i layoutem
  da się otworzyć. Layouty i strony błędów ładują się leniwie (bundle początkowy 391 kB zamiast 499 kB).
- **Panel:** trasy pod `/panel` według sidebaru z Figmy (`PanelPaths`): dashboard, rezerwacje, wydania, zwroty,
  samochody, zarządzanie flotą, klienci, a dla administratora `/panel/admin/kategorie|slowniki|uzytkownicy`. Liczniki
  przy pozycjach sidebaru doda CRS-22 (z `GET /api/staff/reservations/counts`).
- **Rejestracja:** backend nie loguje po rejestracji, więc `AuthStore.register` po utworzeniu konta woła `login`.
- **401:** interceptor czyści sesję w `AuthStore`. `me` i `login` wyłączają przekierowanie
  (`REDIRECT_ON_UNAUTHORIZED`, przeniesiony do `core/http/http-context.ts`, żeby nie było cyklu importów).
- **Guardy:** `authGuard` i `roleGuard` jako `canMatch` (lazy chunk nie pobiera się bez uprawnień), `guestOnlyGuard`
  jako `canActivate` na `/logowanie` i `/rejestracja`.
- **Skip link i focus:** `app-skip-link` w każdym layoucie, `main[appMainContent]` dostaje focus po każdej nawigacji.
- **Testy:** `AuthStore` (`HttpTestingController`), guardy dla gościa, klienta, pracownika i administratora,
  `app.routes.spec.ts` (layouty, sekcja Administracja tylko dla administratora, 404). Test strony logowania należy do
  CRS-27.
- **Uwaga dla dev:** w panelu podglądu, który nie renderuje klatek (ukryta karta), `withViewTransitions` wstrzymuje
  nawigację. W zwykłej przeglądarce problem nie występuje.

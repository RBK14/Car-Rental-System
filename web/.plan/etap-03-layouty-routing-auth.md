# Etap 3: Layouty, routing i auth

**Zadanie:** CRS-25 (3.1–3.3, 3.5) · gałąź `feature/CRS-25-angular-app-skeleton`; CRS-27 (3.4 logowanie i rejestracja) · gałąź `feature/CRS-27-public-search-account`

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

- [ ] Każdy feature ma `*.routes.ts` ładowany przez `loadChildren`, strony przez `loadComponent`.
- [ ] Parametry tras i query params trafiają do komponentów przez `input()` (`withComponentInputBinding`).
- [ ] Rola Admin dziedziczy uprawnienia Staff (WN-05, RB-18). `roleGuard('Staff')` przepuszcza Admina.
- [ ] Trasy panelu pod `/panel`, a sidebar pokazuje pozycje admina tylko dla roli Admin.

### 3.2 Layouty (`core/layout/`)

- [ ] `PublicLayout`: `app-navbar` (Guest/User, linki „Samochody”, „Moje rezerwacje”, menu z wylogowaniem i linkiem do
      panelu dla Staff/Admin) + `<router-outlet>` + `app-footer`.
- [ ] `AuthLayout`: panel marki (lewa kolumna z makiety) + formularz.
- [ ] `PanelLayout`: `app-sidebar` (pozycje zależne od roli) + `app-topbar` (użytkownik, wylogowanie) + treść.
- [ ] Link „Przejdź do treści” (skip link) w każdym layoucie, `main` z `id` i focusem po nawigacji.

### 3.3 Sesja (`core/auth/`)

- [ ] `AuthApi`: fasada na wygenerowanym serwisie Auth (`register`, `login`, `logout`, `me`).
- [ ] `AuthStore` (`providedIn: 'root'`):
  - `user = signal<CurrentUser | null>`, `status: 'unknown' | 'authenticated' | 'anonymous'`,
  - `isAuthenticated`, `roles`, `hasRole(role)` jako `computed`,
  - `login()`, `register()`, `logout()`, `refresh()`.
- [ ] `provideAppInitializer(() => inject(AuthStore).refresh())`: `GET /api/auth/me` przy starcie. 401 oznacza stan
      anonimowy, nie błąd.
- [ ] Guardy funkcyjne: `authGuard` (przekierowanie na `/logowanie?returnUrl=`), `guestOnlyGuard`, `roleGuard(role)`.
- [ ] Interceptor 401 z etapu 0 współpracuje z `AuthStore` (czyści sesję) i nie zapętla się na `/api/auth/me`.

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

- [ ] 404 (`**`), 403 (`/brak-dostepu`), ogólny błąd sieci (komponent z ponowieniem).

## Do zweryfikowania na prawdziwym API

- Cookie sesji ma `Secure` i `SameSite=Strict`. Sprawdzić, że przez dev proxy (`http://localhost:4200`) przeglądarka je
  zapisuje i odsyła, także w Firefoksie i Safari. Jeśli nie, uruchomić `ng serve --ssl` albo wystawić backend przez
  HTTPS w proxy.
- Wylogowanie i zmiana roli lub blokada konta przez admina: sesja kończy się po `SecurityStampValidationInterval`, a
  front reaguje na 401.

## Testy

- [ ] `AuthStore`: refresh (200 i 401), login, logout (`HttpTestingController`).
- [ ] Guardy: dostęp anonimowy, Customer, Staff i Admin.
- [ ] Strona logowania: walidacja, błąd z serwera, przekierowanie (Testing Library + MSW).

## Definition of Done

- Rejestracja, logowanie, wylogowanie i odświeżenie strony z zachowaną sesją działają na prawdziwym backendzie.
- Nawigacja między layoutami, guardy ról i strony 403 i 404 działają.

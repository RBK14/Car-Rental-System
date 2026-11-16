# Plan implementacji frontendu (Angular 22)

Plan główny. Szczegóły każdego etapu są w osobnych plikach (`etap-XX-*.md`).

## Cel

Zbudować kompletny frontend wypożyczalni (23 ekrany z Figmy) tak, aby **większość pracy nie czekała na backend**.
Front piszemy od razu pod docelowe URL-e i kontrakty API. Brakujące endpointy w dev i w testach podmienia
MSW (Mock Service Worker). Gdy backend dowiezie endpoint, wyłączamy jego mock i regenerujemy typy. Widoki się nie zmieniają.

## Źródła

- Dokumentacja (Notion): _Wypożyczalnia samochodów - Internetowe Bazy Danych_: ekrany, reguły biznesowe (RB-xx),
  wymagania niefunkcjonalne (WN-xx), harmonogram.
- Makiety (Figma): plik `glnhNgcWwurMsYCe53C9Nm`, strony `00 · Design System`, `01 · Klient`, `02 · Pracownik`,
  `03 · Administrator`. Linki do ekranów: `https://www.figma.com/design/glnhNgcWwurMsYCe53C9Nm/Makiety?node-id=<id>`.
- Kontrakt API: `backend/src/CarRental.Api/openapi.json` (generowany przy buildzie backendu).

## Stan wyjściowy (16.11.2026)

- `web/`: czysty scaffold Angular 22 (standalone, zoneless, SCSS, Vitest, ESLint z regułami a11y, Prettier, proxy
  `/api` → `http://localhost:5006`). Katalog `src/app/api/` jest zarezerwowany na klienta generowanego Orvalem
  (CRS-25) i wyłączony z lintu i Prettiera.
- Backend: gotowe jest tylko API Identity.

| Gotowe endpointy                                                              | Ekrany           |
| ----------------------------------------------------------------------------- | ---------------- |
| `POST /api/auth/register`, `login`, `logout`, `GET /api/auth/me`              | Klient 09, 10    |
| `GET /api/staff/customers`, `GET /api/staff/customers/{id}`                   | Pracownik 08     |
| `GET/POST /api/admin/users`, `GET /{id}`, `PUT /{id}/role`, `POST /{id}/lock` | Administrator 02 |

Brakuje API dla: katalogu, rezerwacji i płatności, panelu klienta, rezerwacji pracownika, wydań i zwrotów, floty,
dashboardu, cennika i kategorii. Proponowany kontrakt jest w [etap-01](etap-01-kontrakty-i-mocki.md).

## Zasady (obowiązują w każdym etapie)

Pełna wersja obowiązujących reguł: [`web/AGENTS.md`](../AGENTS.md). Uzasadnienia: [etap-00](etap-00-fundament.md).

1. **Komponenty:** standalone, `OnPush`, zoneless, `input()`/`output()`/`model()`, `inject()`, natywny control flow
   (`@if`, `@for`, `@switch`), `@defer` dla ciężkich sekcji.
2. **Stan:** signals (`signal`, `computed`, `linkedSignal`). Odczyty przez `httpResource`/`rxResource`, mutacje
   przez serwisy HTTP. Stan feature'a w serwisie (store) providowanym na trasie. Bez NgRx.
3. **Warstwy:** `core` ← `shared` ← `features`. Feature nie importuje innego feature'a. Komponenty nie używają
   `HttpClient` ani wygenerowanych serwisów API bezpośrednio, tylko przez `data-access` feature'a.
4. **Logika biznesowa w backendzie.** Front nie liczy ceny, dostępności ani dozwolonych przejść statusów. Wyświetla to,
   co zwraca API (w dev: mock).
5. **Teksty:** wszystkie teksty UI wyłącznie w `src/i18n/pl.json` (Transloco), w kodzie i szablonach tylko klucze.
6. **Routing:** lazy loading per feature, funkcyjne guardy, resolvery i interceptory, `withComponentInputBinding()`,
   filtry i paging list w query params.
7. **Formularze:** typowane Reactive Forms. Błędy walidacji z serwera (ProblemDetails `errors` i `codes`) mapowane na
   kontrolki wspólnym helperem.
8. **Dostępność (WN-08):** etykiety, focus, obsługa klawiaturą, kontrast. Reguły `templateAccessibility` w ESLint
   muszą przechodzić.
9. **Testy:** Vitest. Store'y i serwisy przez `HttpTestingController`, strony i komponenty przez Testing Library i
   handlery MSW. Ścieżki krytyczne w e2e (Playwright).

## Etapy

| #   | Etap                                                      | Zależy od | API              | Równolegle    |
| --- | --------------------------------------------------------- | --------- | ---------------- | ------------- |
| 0   | [Fundament](etap-00-fundament.md)                         | –         | –                | nie (wszyscy) |
| 1   | [Kontrakty i mocki](etap-01-kontrakty-i-mocki.md)         | 0         | –                | z 2           |
| 2   | [Design System (shared UI)](etap-02-design-system.md)     | 0         | –                | z 1           |
| 3   | [Layouty, routing, auth](etap-03-layouty-routing-auth.md) | 1, 2      | gotowe           | nie           |
| 4   | [Funkcje z gotowym API](etap-04-funkcje-z-gotowym-api.md) | 3         | gotowe           | tak           |
| 5   | [Katalog publiczny](etap-05-katalog-publiczny.md)         | 3         | mock             | tak           |
| 6   | [Proces rezerwacji](etap-06-proces-rezerwacji.md)         | 5         | mock             | tak           |
| 7   | [Panel klienta](etap-07-panel-klienta.md)                 | 3         | mock             | tak           |
| 8   | [Panel pracownika](etap-08-panel-pracownika.md)           | 4         | mock / częściowo | tak           |
| 9   | [Kategorie i cennik](etap-09-kategorie-i-cennik.md)       | 4         | mock             | tak           |
| 10  | [Utwardzenie i wdrożenie](etap-10-utwardzenie.md)         | 5–9       | prawdziwe        | –             |

Etapy 0–3 są sekwencyjne i dają wspólne fundamenty. Etap 4 ustala wzorce listy i formularza z prawdziwym API.
Etapy 5–9 można rozdzielić między osoby.

```
0 ──┬── 1 ──┐
    └── 2 ──┴── 3 ── 4 ──┬── 8
                │        └── 9
                ├── 5 ── 6
                └── 7
                         (5–9) ── 10
```

## Zadania (CRS) i gałęzie

Zgodnie z konwencją repo jedna gałąź przypada na jedno zadanie nadrzędne z tablicy (`feature/CRS-<id>-<slug>`).
Commity mają numer podzadania (`CRS-<id podzadania>: opis`). CRS-5 (makiety) jest zrobione.

| Zadanie | Nazwa na tablicy                                             | Gałąź                                  | Etapy                                                          | Zależy od |
| ------- | ------------------------------------------------------------ | -------------------------------------- | -------------------------------------------------------------- | --------- |
| CRS-25  | Szkielet aplikacji Angular                                   | `feature/CRS-25-angular-app-skeleton`  | 0, 1, 2, 3 (bez ekranów logowania i rejestracji)               | –         |
| CRS-27  | Ekrany publiczne: wyszukiwarka i konto                       | `feature/CRS-27-public-search-account` | 3.4 (logowanie, rejestracja), 5                                | CRS-25    |
| CRS-17  | Ekrany klienta: rezerwacja, płatność, moje rezerwacje        | `feature/CRS-17-booking-payment`       | 6, 7                                                           | CRS-27    |
| CRS-24  | Ekrany zarządzania: flota, kategorie, cennik, użytkownicy    | `feature/CRS-24-management-screens`    | 4.1 (użytkownicy), 8B (flota), 9                               | CRS-25    |
| CRS-22  | Panel pracownika: rezerwacje i obsługa wynajmu               | `feature/CRS-22-staff-rentals`         | 4.2 (klienci), 8A (rezerwacje, wydanie, zwrot), 8C (dashboard) | CRS-25    |
| nowe    | do założenia, np. „Testy e2e, dostępność i wdrożenie frontu” | `feature/CRS-<id>-frontend-hardening`  | 10                                                             | wszystkie |

Uwagi do podziału:

- **Etap 3 jest podzielony.** Infrastruktura sesji (`AuthStore`, guardy, layouty, strony 403 i 404) zostaje w CRS-25,
  bo potrzebują jej wszystkie pozostałe zadania. Ekrany logowania i rejestracji (sekcja 3.4) trafiają do CRS-27, bo
  to „konto” z jego nazwy. Jeśli wolicie mieć cały etap 3 w CRS-25, CRS-27 obejmie tylko etap 5.
- **Etap 4 jest podzielony** według nazw zadań: użytkownicy i role należą do zarządzania (CRS-24), a klienci do
  obsługi wynajmu (CRS-22). Wzorce listy i formularza (sekcja „Wzorzec listy” w etapie 4) buduje to zadanie, które
  pierwsze dojdzie do ekranu listy, i od razu umieszcza je w `shared`.
- **Etap 8 jest podzielony:** flota (8B) to zarządzanie (CRS-24), a rezerwacje, wydania, zwroty i dashboard (8A, 8C)
  to obsługa wynajmu (CRS-22).
- **Etap 10 nie ma zadania na tablicy.** Proponujemy osobne zadanie. Alternatywnie testy e2e mogą trafiać do zadań
  funkcji, a wdrożenie do zadania backendowo-infrastrukturalnego.
- **Kolejność:** CRS-25 → równolegle CRS-27, CRS-24 i CRS-22 → CRS-17 (po CRS-27, bo proces rezerwacji startuje ze
  szczegółów auta) → etap 10. Kontrakt roboczy z etapu 1 (CRS-25) obejmuje endpointy wszystkich zadań, więc żadne z nich
  nie czeka na backend.

## Podpinanie endpointów (proces ciągły, nie osobny etap)

Gdy backend zmerguje endpoint:

1. Zregenerować klienta: `npm run api:generate` (Orval z `openapi.json`).
2. Usunąć endpoint z kontraktu roboczego (`web/api-draft/openapi.draft.yaml`) i zregenerować. Importy z
   `@api/draft` przestaną się kompilować, a kompilator wskaże wszystkie miejsca do przepięcia na `@api/generated`.
3. Poprawić mappery w `data-access`, jeśli kontrakt się rozjechał. Widoki zostają bez zmian.
4. Wyłączyć handler MSW dla endpointu (rejestr w `src/mocks/handlers.ts`). Handler zostaje w testach, jeśli jest
   używany.
5. Test ręczny na prawdziwym API (logowanie, błędy 400, 401, 403, 404 i 409) i zaktualizowanie tabeli statusu poniżej.

## Status podpięcia API

| Domena                | Kontrakt uzgodniony | Front (mock) | Backend | Podpięte |
| --------------------- | ------------------- | ------------ | ------- | -------- |
| Auth                  | tak                 | –            | tak     | –        |
| Użytkownicy (admin)   | tak                 | –            | tak     | –        |
| Klienci (staff)       | tak                 | –            | tak     | –        |
| Katalog publiczny     | –                   | –            | –       | –        |
| Rezerwacje i płatność | –                   | –            | –       | –        |
| Rezerwacje klienta    | –                   | –            | –       | –        |
| Rezerwacje pracownika | –                   | –            | –       | –        |
| Wydania i zwroty      | –                   | –            | –       | –        |
| Flota                 | –                   | –            | –       | –        |
| Dashboard             | –                   | –            | –       | –        |
| Kategorie i cennik    | –                   | –            | –       | –        |

## Otwarte pytania do backendu i dokumentacji

Blokują ustalenie kontraktu, nie pisanie widoków. Do rozstrzygnięcia w etapie 1.

1. **Dane kierowcy** (Klient 04): data urodzenia, adres, numer prawa jazdy i data jego wydania nie mają miejsca w
   modelu (`ApplicationUser` ma imię i nazwisko, `Reservation` nie przechowuje kierowcy).
2. **Kategorie** (Administrator 01): makieta ma opis, kaucję i flagę „aktywna”. `Category` ma tylko `Name` i
   `DailyRate`.
3. **Cennik** (Pracownik 09): makieta ma kartę „Historia” zmian cen, a model nie przechowuje historii stawek.
4. **Wyliczony status auta:** „Zarezerwowany”, „Wynajęty” i „Opóźniony zwrot” wynikają z rezerwacji. Domena ma tylko
   `Available`, `Unavailable` i `Retired`, więc API musi zwracać status wyliczony.
5. **Dozwolone akcje rezerwacji:** proponujemy pole `allowedActions` w odpowiedzi, aby nie powielać RB-08, RB-16 i
   RB-22 na froncie.
6. **Odblokowanie konta:** jest `POST /api/admin/users/{id}/lock`, brak `unlock`.
7. **Logowanie:** makieta ma „Zapomniałeś hasła?” i „Kontynuuj jako gość”, a API nie ma resetu hasła. Czy gość może
   rezerwować bez konta?
8. **Kary i zmiany terminu:** domena ma `PenaltyAmount` i zdarzenia `CarReplaced` i `TermExtended`, a dokumentacja
   (RB-17, RB-24) ich nie przewiduje w MVP. Czy pokazujemy je w UI?
9. **Treści marketingowe:** ocena, „Popularne” i statystyki na ekranach logowania i strony głównej. Treść statyczna czy
   dane z API?
10. **Zdjęcia aut:** `Car.PhotoPath` – jak serwowane (URL z API, pliki statyczne) i jak wgrywane.

11. **Typy liczb w `openapi.json`:** .NET dokumentuje liczby jako `integer | string`. Front obchodzi to transformacją
    w `orval.config.ts`; docelowo backend powinien opisywać liczby jako liczby (np. `JsonNumberHandling.Strict`).

12. **Odczyt słowników przez pracownika:** CRS-109 umieszcza słowniki pod `/api/admin` z odczytem dla pracownika, a
    grupa `/api/admin` wymaga roli Admin dla każdego endpointu. Backend musi dopuścić `GET` dla Staff (albo dać
    osobny odczyt pod `/api/staff`).
13. **Reszta kontraktu roboczego a tablica:** zadania backendowe na tablicy (CRS-11, 104–113) opisują endpointy
    katalogu, rezerwacji, pracownika i floty inaczej niż `api-draft` (np. `from`/`to` zamiast `startAt`/`endAt`,
    `/api/reservations/mine`, `/pay`, `/api/staff/cars/summary`, `POST .../photo`, inne kody błędów). Do wyrównania
    przed implementacją ekranów.

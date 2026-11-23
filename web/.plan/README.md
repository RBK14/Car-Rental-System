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

Stan na 23.11.2026. „Klient” to wygenerowany klient (`@api/generated` albo `@api/draft`), „Mock” to domena w
`src/mocks/handlers.ts` (`tak` – włączona domyślnie w dev, `testy` – tylko testy i praca bez backendu), „Ekrany” to
widoki korzystające z prawdziwego API.

| Domena                                 | Klient    | Mock  | Backend          | Ekrany |
| -------------------------------------- | --------- | ----- | ---------------- | ------ |
| Auth (logowanie, rejestracja, sesja)   | generated | testy | tak              | –      |
| Profil, liczniki i odblokowanie kont   | draft     | tak   | CRS-113          | –      |
| Użytkownicy (admin)                    | generated | –     | tak              | –      |
| Klienci (staff)                        | generated | –     | tak              | –      |
| Katalog publiczny                      | draft     | tak   | CRS-104, CRS-108 | –      |
| Rezerwacje i płatność klienta          | generated | testy | tak              | –      |
| Liczniki zakładek „Moje rezerwacje”    | draft     | tak   | CRS-112          | –      |
| Rezerwacje pracownika, wydania, zwroty | generated | testy | tak              | –      |
| Dashboard i konflikty                  | generated | testy | tak              | –      |
| Wyszukiwanie w panelu                  | draft     | tak   | brak zadania     | –      |
| Flota                                  | generated | testy | tak              | –      |
| Kafelki floty                          | draft     | tak   | CRS-111          | –      |
| Słowniki floty                         | generated | testy | tak              | –      |
| Kategorie i cennik                     | generated | testy | tak              | –      |

Rozszerzenia istniejących endpointów pojawią się po regeneracji klienta, bez zmian w drafcie: telefon w
`GET /api/auth/me` i liczba rezerwacji w `GET /api/staff/customers` (CRS-113), filtr grupy w
`GET /api/reservations/mine` oraz auto i historia w `GET /api/reservations/{id}` (CRS-112), status wyliczany aut
(CRS-111), zaległość i filtr `hasBalance` w `GET /api/staff/customers` (CRS-118).

## Pytania do backendu i dokumentacji

### Rozstrzygnięte (Notion: reguły biznesowe, „Architektura i decyzje techniczne”, rejestr decyzji, zadania CRS)

1. **Dane kierowcy:** nie są przechowywane (bez prawa jazdy, daty urodzenia i adresu). Klient podaje imię, nazwisko i
   telefon z konta, które poprawia przez `PUT /api/auth/me` (CRS-113).
2. **Kategorie:** tylko nazwa i stawka dobowa; opis, kaucja i widoczność są poza MVP.
3. **Cennik:** historia zmian stawek jest poza MVP. Stawki zmienia administrator (RB-18).
4. **Wyliczony status auta:** API zwraca Zarezerwowany, Wynajęty i Opóźniony zwrot obok statusów ręcznych (CRS-111).
   Dashboard już je liczy (`fleet` w `GET /api/staff/dashboard`), „dzisiaj” wyznacza serwer w strefie biznesowej
   (CRS-122).
5. **Odblokowanie konta:** `POST /api/admin/users/{id}/unlock` (CRS-113).
6. **Logowanie:** rezerwacja wymaga konta (WF-05, UC-06), więc „Kontynuuj jako gość” znika. Przypomnienie hasła i
   inne e-maile są poza MVP.
7. **Kary i zmiany terminu:** są w MVP – zamiana auta przed wydaniem, wydłużenie opóźnionego zwrotu z opcjonalną karą,
   saldo i dopłaty (RB-17, RB-24, RB-26–RB-31).
8. **Zdjęcia aut:** `POST /api/staff/cars/{id}/photo`, pliki serwowane pod `/media` (CRS-103).
9. **Odczyt słowników przez pracownika:** `GET /api/staff/fleet/{makes,models,equipment}`, zapis i usuwanie pod
   `/api/admin/fleet/*` (CRS-109, CRS-119).
10. **Wersjonowanie:** backend pilnuje współbieżności przez `xmin` bez pola `version` w API. Konflikt to 409 z kodem
    `*.ConcurrentModification`; front pokazuje komunikat i przeładowuje dane.
11. **Kody błędów i kształty DTO:** obowiązują te z `openapi.json` (kody ze wszystkich modułów mają teksty w
    `pl.json`). Mocki zwracają te same kody i kształty.

### Otwarte

1. **Dozwolone akcje rezerwacji:** backend nie zwraca `allowedActions`. Bez tego pola front musiałby sam wybierać
   przyciski na podstawie statusu (i terminu), czyli powielać reguły przejść, czego zabrania zasada 4. Do decyzji:
   poprosić backend o pole (np. przy CRS-112) albo pokazywać akcje według statusu i polegać na błędach 409.
2. **Wyszukiwanie w panelu** (`GET /api/staff/search`): po usunięciu CRS-114 żadne zadanie go nie obejmuje. Zostaje w
   kontrakcie roboczym i mocku; do decyzji, czy topbar panelu ma globalne wyszukiwanie.
3. **Treści marketingowe:** ocena i statystyki na ekranach logowania i strony głównej. Polecane auta są w API
   (`GET /api/catalog/featured`), reszta to na razie treść statyczna w `pl.json`.
4. **Typy liczb w `openapi.json`:** .NET dokumentuje liczby jako `integer | string`. Front obchodzi to transformacją
   w `orval.config.ts`; docelowo backend powinien opisywać liczby jako liczby (np. `JsonNumberHandling.Strict`).
5. **Założenia w `api-draft`** (oznaczone „Assumption”): kształt kafelków floty (jak `fleet` na dashboardzie),
   parametry i sortowanie katalogu, nazwy pól `CatalogCarItem` (`categoryName`, a backend w innych DTO używa
   `category`). Backend potwierdza je, implementując endpoint.
6. **Nazwy gałęzi:** tablica w Notion podaje dla zadań frontu inne gałęzie (`feature/CRS-25-web-shell`,
   `CRS-27-web-public`, `CRS-17-web-client`, `CRS-22-web-staff`, `CRS-24-web-management`) niż tabela wyżej.

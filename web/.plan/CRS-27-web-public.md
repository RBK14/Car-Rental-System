# CRS-27: Ekrany publiczne – wyszukiwarka i konto

**Gałąź:** `feature/CRS-27-web-public` (od `feature/CRS-25-angular-app-skeleton`; po merge'u CRS-25 scalić `main`)
**Źródła:** zadanie „Ekrany publiczne: wyszukiwarka i konto” na tablicy Scrum (Notion ma pierwszeństwo nad planem),
strona „Ekrany aplikacji” (część publiczna 1–3 i 9), Figma `01 · Klient`, etapy 3.4 i 5 planu.
**Zależy od:** CRS-25. **Blokuje:** CRS-17 (rezerwacja startuje ze szczegółów auta).

## Zakres według Notion

- Strona główna z formularzem terminu.
- Wyniki z filtrami (kategoria, cena, marka, skrzynia, miejsca, napęd, paliwo) w query params i z paginacją.
- Szczegóły auta z ceną za termin, informacją o gwarancji kategorii i skrzyni („lub podobny”, RB-28) i przyciskiem
  „Zarezerwuj”.
- Logowanie i rejestracja: formularze z walidacją i wymaganiami hasła, komunikat blokady konta, wylogowanie, po
  zalogowaniu powrót do wybranego auta.

Sesja (`AuthStore`, odczyt `/api/auth/me` przy starcie), guardy `authGuard`, `roleGuard` i `guestOnlyGuard` oraz
wylogowanie z menu są już w CRS-25. Notion przypisuje je do tego zadania, ale CRS-27 tylko z nich korzysta.

## Ekrany

| Ekran (Figma `01 · Klient`)    | Węzeł     | Trasa                        |
| ------------------------------ | --------- | ---------------------------- |
| 01 Strona główna               | `50:2176` | `/`                          |
| 02 Lista dostępnych samochodów | `50:2490` | `/samochody`                 |
| 03 Szczegóły samochodu         | `50:2817` | `/samochody/:id`             |
| 08 Logowanie                   | `52:1433` | `/logowanie` (layout auth)   |
| 09 Rejestracja                 | `52:1513` | `/rejestracja` (layout auth) |
| 14 Regulamin                   | `53:2484` | `/regulamin`                 |

Regulaminu nie ma w zadaniu, ale link do niego jest w stopce i przy akceptacji w rezerwacji (CRS-17). Treść statyczna w
`pl.json`.

## Stan API (24.11.2026)

| Endpoint                              | Stan                         | Klient                               |
| ------------------------------------- | ---------------------------- | ------------------------------------ |
| `POST /api/auth/login`, `register`    | gotowy                       | `@api/generated` (przez `AuthStore`) |
| `GET /api/catalog/cars`, `/cars/{id}` | gotowy (CRS-104)             | `@api/generated`                     |
| `GET /api/catalog/filters`            | mock (CRS-108, do zrobienia) | `@api/draft`                         |
| `GET /api/catalog/featured`           | mock (CRS-108)               | `@api/draft`                         |

Wyszukiwanie wymaga terminu: bez `from`/`to` backend zwraca 400 `Catalog.InvalidDateRange`. Filtry kategorii i marki są
pojedyncze (`categoryId`, `makeId`), sortowanie: `price`, `make`, `model`, `seats` (z minusem malejąco).

## Kroki

### 1. Wspólne narzędzia (tworzy to zadanie, używają CRS-17 i CRS-24)

- [x] `shared/util/dates/rental-period.ts`: walidator grupy formularza dla terminu (zwrot po odbiorze, RB-02; odbiór nie
      w przeszłości), zamiana daty i godziny z pól formularza (czas Europe/Warsaw) na ISO z offsetem i z powrotem
      (`businessOffset` z CRS-25). Testy granic doby i zmiany czasu.
- [x] Etykiety enumów w `pl.json`: `enums.Transmission`, `enums.Drivetrain`, `enums.FuelType`.

### 2. Data-access katalogu (`features/public/data-access`)

- [x] `SearchCriteria` ↔ query params (`od`, `do`, `kategoria`, `marka`, `skrzynia`, `naped`, `paliwo`, `miejsca`,
      `cenaMax`, `sort`, `strona`). Niepoprawne wartości z URL są pomijane.
- [x] `CatalogStore` providowany na trasie: `filters` (draft `/api/catalog/filters`), `results` (`httpResource` z
      `searchCars`), `car` (`getCatalogCar`). Mappery DTO → model (`CatalogCar` z ceną za termin).
- [x] Featured: draft `/api/catalog/featured` (karta bez ceny za okres, cena „od … / doba”).

### 3. Strona główna

- [x] Hero (Display XL z makiety) z `app-search-bar`: data i godzina odbioru i zwrotu (natywne `input` date/time),
      lokalizacja jako tekst (jedna lokalizacja, RB-12). Submit prowadzi do `/samochody` z kryteriami.
- [x] Sekcje „Popularne” (3 × `app-car-card` z featured) i „Jak to działa” (`id="jak-to-dziala"`, 3 ×
      `app-feature-item`) w `@defer (on viewport)`. Teksty statyczne w `pl.json`.

### 4. Lista dostępnych aut

- [x] Search bar wypełniony z URL. Bez terminu: zamiast listy `app-empty-state` z prośbą o wybór terminu (API wymaga
      terminu).
- [x] `app-filters-panel` (formularz, „Zastosuj filtry” i „Wyczyść”): kategoria i marka (select), cena za dobę
      (`app-range-slider`, zakres z filters; wysyłamy tylko `priceMax`), skrzynia, miejsca, napęd, paliwo.
- [x] Toolbar: liczba wyników, chip z terminem, sortowanie. Siatka `app-car-card` (cena za dobę i za cały okres:
      `dailyRate`, `days`, `totalPrice` z API, RB-06) + `app-pagination`.
- [x] Stany: ładowanie (skeleton kart), pusty „Brak dostępnych samochodów w tym terminie” z „Wyczyść filtry”, błąd z
      ponowieniem, 400 terminu przy polach search bara.

### 5. Szczegóły auta

- [x] Termin z query params. `app-car-photo` LG, nazwa, badge kategorii, `app-spec-tile` (miejsca, skrzynia, napęd,
      paliwo), wyposażenie (`app-check-item`), karta „Warunki” (RB-12, RB-13, RB-28).
- [x] `app-booking-summary` z ceną za termin z API i notką „lub podobny”. „Zarezerwuj” prowadzi do
      `/rezerwacja/:carId?od=&do=` (trasa CRS-17; dla gościa `authGuard` przekierowuje na logowanie z `returnUrl`).
- [x] `available: false`: przycisk wyłączony, alert i link do listy z tym samym terminem. 404 `Catalog.CarNotFound`:
      `app-empty-state` z powrotem do listy.

### 6. Logowanie i rejestracja (`features/account/pages`)

- [x] Logowanie: e-mail, hasło (`NonNullableFormBuilder`), przycisk z `loading`, błędy `Identity.InvalidCredentials`,
      `Identity.LockedOut` (blokada po nieudanych próbach) i `Identity.AccountLocked` (zablokowane przez administratora)
      w `app-alert`. Bez „Zapomniałeś hasła?”, „Kontynuuj jako gość” i „Zapamiętaj mnie” (decyzje w Notion).
- [x] Rejestracja: imię, nazwisko, e-mail, telefon, hasło z podpowiedzią polityki (8 znaków, wielka i mała litera, cyfra,
      znak specjalny), powtórz hasło (walidator grupy), akceptacja regulaminu. Błędy z serwera przez `applyServerErrors`
      (`Identity.EmailTaken`, `Identity.PasswordTooWeak`, …). `AuthStore.register` loguje po utworzeniu konta.
- [x] Po sukcesie: `returnUrl` (np. szczegóły auta z terminem) albo domyślnie `/` dla klienta i `/panel` dla
      pracownika i administratora. Link między ekranami logowania i rejestracji z zachowaniem `returnUrl`.

### 7. Regulamin

- [x] Strona `/regulamin` z treścią z `pl.json` (zasady z RB-06, RB-08, RB-21, RB-23, RB-28).

## Testy

- [x] `SearchCriteria` ↔ query params, walidator terminu, konwersja strefy czasowej.
- [x] Lista: zmiana filtra zmienia URL i wyniki, stan bez terminu, stan pusty (Testing Library + MSW).
- [x] Szczegóły: auto niedostępne, 404, link „Zarezerwuj” z terminem.
- [x] Logowanie: walidacja, błędy z serwera, przekierowanie na `returnUrl`. Rejestracja: hasła różne, `EmailTaken`.

## Definition of Done

- Gość przechodzi: strona główna → termin → lista z filtrami → szczegóły → „Zarezerwuj” → logowanie → powrót do auta.
- Wyszukiwarka i szczegóły działają na prawdziwym backendzie, filtry i polecane auta na mocku do czasu CRS-108.
- `lint`, `format:check`, `test`, `build` przechodzą; wygenerowany klient aktualny względem `main`.

## Realizacja

- Termin w URL w czasie biznesowym bez offsetu (`od=2026-12-04T10:00`), do API jako ISO z offsetem Europe/Warsaw
  (`shared/util/dates/rental-period.ts`). Pomocnicze `shared/util/http/data-resource.ts` (zasób z mapperem DTO → model)
  i `shared/util/cars/car-enums.ts` są wspólne dla CRS-24 i CRS-17 (kopiowane bez zmian).
- `app-car-card` dostał `priceNote` (cena za cały okres pod stawką dobową).
- Testy stron przez prawdziwą mapę tras z MSW: `src/testing/app-testing.ts` (`openApp`, `fakeAuthStore`).

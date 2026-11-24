# CRS-17: Ekrany klienta – rezerwacja, płatność, moje rezerwacje

**Gałąź:** `feature/CRS-17-web-client` (od `feature/CRS-25-angular-app-skeleton`; przed startem scalić `main` z CRS-27)
**Źródła:** zadanie „Ekrany klienta: rezerwacja, płatność, moje rezerwacje” na tablicy Scrum (Notion ma pierwszeństwo
nad planem), strona „Ekrany aplikacji” (klient 4–8 i 10–11), reguły biznesowe, Figma `01 · Klient`, etapy 6 i 7 planu.
**Zależy od:** CRS-25 i CRS-27 (wejście do rezerwacji ze szczegółów auta, `rental-period.ts`, enumy). Mapa akcji i
komponenty rezerwacji z CRS-22 (krok 1 tam).

## Zakres według Notion

- **Proces rezerwacji:** potwierdzenie danych z konta, podsumowanie (wybrane auto, gwarantowana kategoria i skrzynia,
  stawka, doby, cena), akceptacja regulaminu. Po utworzeniu numer i „Przejdź do płatności”; przy 409 powrót do
  wyszukiwania.
- **Płatność:** karta płatności w nowej karcie z kwotą (saldem) i przyciskiem „Zapłać” blokowanym do odpowiedzi, ekran
  potwierdzenia. Ta sama strona obsługuje dopłatę.
- **Moje rezerwacje:** lista aktywnych i historycznych, szczegóły z przypisanym autem, historią i saldem, przycisk
  dopłaty, anulowanie z potwierdzeniem przed wydaniem.

## Decyzje (Notion ma pierwszeństwo nad planem)

- **„Dane kierowcy” to potwierdzenie danych z konta.** Rezerwacja nie przechowuje kierowcy; klient widzi imię,
  nazwisko i telefon z konta i może je poprawić (`PUT /api/auth/me`, CRS-113). Bez osobnego formularza danych.
- **„Moje konto” (Figma 15) należy do tego zadania**: nie ma go na liście ekranów w Notion, ale jest decyzja o edycji
  imienia, nazwiska i telefonu przez klienta (CRS-113).
- **Bez `allowedActions`.** Przyciski „Zapłać” i „Anuluj” wynikają ze statusu i salda (mapa z CRS-22,
  `shared/util/reservations/reservation-actions.ts`); 409 (`Reservations.CannotPay`, `CannotCancel`) daje komunikat i
  przeładowanie.
- **„Płatność w nowej karcie”** rozumiemy jako osobny ekran płatności testowej (`/rezerwacja/platnosc/:id`) otwierany z
  rezerwacji, z którego wraca się na potwierdzenie. Do potwierdzenia z zespołem, jeśli chodzi o kartę przeglądarki.

## Ekrany

| Ekran (Figma `01 · Klient`)              | Węzeł     | Trasa                                         |
| ---------------------------------------- | --------- | --------------------------------------------- |
| 04 Podsumowanie rezerwacji               | `51:1011` | `/rezerwacja/:carId?od=&do=`                  |
| 05 Rezerwacja oczekująca na płatność     | `51:1311` | `/konto/rezerwacje/:id` (stan PendingPayment) |
| 06 Testowa karta płatności               | `51:1499` | `/rezerwacja/platnosc/:id`                    |
| 07 Potwierdzenie płatności               | `51:1550` | `/rezerwacja/platnosc/:id` (po sukcesie)      |
| 10 Moje rezerwacje                       | `52:1623` | `/konto/rezerwacje`                           |
| 11 Szczegóły rezerwacji                  | `53:1743` | `/konto/rezerwacje/:id`                       |
| 12 Anulowanie rezerwacji (potwierdzenie) | `53:2041` | dialog na szczegółach                         |
| 13 Szczegóły rezerwacji – dopłata salda  | `53:2175` | `/konto/rezerwacje/:id` (saldo > 0)           |
| 15 Moje konto                            | `66:5075` | `/konto`                                      |

Trasy są już w `booking.routes.ts` i `account.routes.ts` (placeholdery z CRS-25, `authGuard`). Ekran 05 to widok
szczegółów rezerwacji w statusie „Oczekuje na płatność”, więc po utworzeniu przechodzimy na szczegóły.

## Stan API (24.11.2026)

| Endpoint                                                            | Stan                          | Klient           |
| ------------------------------------------------------------------- | ----------------------------- | ---------------- |
| `POST /api/reservations`, `GET /mine`, `GET /{id}`, `pay`, `cancel` | gotowy (CRS-11, CRS-105)      | `@api/generated` |
| `GET /api/catalog/cars/{id}?from&to` (cena przed utworzeniem)       | gotowy (CRS-104)              | `@api/generated` |
| `GET /api/reservations/mine/counts` (zakładki)                      | mock (CRS-112)                | `@api/draft`     |
| Filtr grupy w `/mine`, auto i historia w `/{id}`                    | rozszerzenia (CRS-112)        | po regeneracji   |
| `PUT /api/auth/me`, telefon w `GET /me`                             | mock i rozszerzenie (CRS-113) | `@api/draft`     |

**Uwaga:** dziś `ReservationResponse` klienta ma tylko `carId`, `categoryId` i `transmission`, bez nazwy auta, zdjęcia i
historii. Do czasu CRS-112 mapper uzupełnia auto z `GET /api/catalog/cars/{carId}?from&to` (termin rezerwacji), a
historia i lista płatności są ukryte. Po regeneracji klienta mapper przechodzi na pola z rezerwacji; widoki się nie
zmieniają. Zakładki „Aktywne / Historia / Anulowane” do tego czasu filtrują po `status` z mapy grup.

## Kroki

### 1. Data-access (`features/booking`, `features/account`)

- [x] `BookingStore` (trasa `/rezerwacja`): auto i cena za termin z katalogu, utworzenie rezerwacji, płatność.
- [x] `MyReservationsStore` (trasa `/konto`): lista, liczniki, szczegóły, płatność, anulowanie. Mapper DTO → model
      rezerwacji (status, saldo, auto, termin, akcje z mapy).
- [x] `ProfileStore`: odczyt z `AuthStore`, zapis `PUT /api/auth/me` (draft) i `AuthStore.refresh()`.

### 2. Podsumowanie rezerwacji (`/rezerwacja/:carId`)

- [x] Auto i termin z URL (bez nich powrót do `/samochody`). Layout z `app-stepper` (Pojazd, Dane, Podsumowanie,
      Płatność) i `app-booking-summary` (stawka, doby, cena z API, notka „lub podobny”, RB-28).
- [x] Karta „Twoje dane”: imię, nazwisko, telefon i e-mail z konta, link „Popraw” do `/konto` z `returnUrl`.
- [x] Checkbox akceptacji regulaminu z linkiem do `/regulamin` (`acceptTerms`, `Reservations.TermsNotAccepted`).
- [x] „Potwierdź rezerwację”: `POST /api/reservations`, przycisk z `loading`. Sukces: szczegóły rezerwacji z numerem
      (`R-2026-000123`) i „Przejdź do płatności”. 409 `Reservations.Overlap`, `CarUnavailable`, `CarStillRented`:
      komunikat i powrót do `/samochody` z tym samym terminem. 400 `StartInPast` przy terminie.

### 3. Płatność testowa (`/rezerwacja/platnosc/:id`)

- [x] Kwota do zapłaty = saldo z serwera (pierwsza płatność i dopłata po karze, RB-29). Alert „Płatność testowa – środki
      nie zostaną pobrane”. Bez formularza karty, bez limitu czasu (RB-21).
- [x] „Zapłać”: `POST .../pay`, przycisk zablokowany do odpowiedzi; ponowienie jest bezpieczne (saldo 0 → 200, RB-20,
      WN-10). 409 `CannotPay`, `PaymentDeclined`: komunikat.
- [x] Po sukcesie potwierdzenie na tej samej trasie (status „Potwierdzona”, RB-25; focus na nagłówku i komunikat
      `LiveAnnouncer`), przyciski „Moje rezerwacje” i „Strona główna”. Saldo 0 przy wejściu: od razu potwierdzenie.

### 4. Moje rezerwacje (`/konto/rezerwacje`)

- [x] Zakładki Aktywne, Historia, Anulowane z licznikami (draft `mine/counts`) w URL.
- [x] Lista `app-reservation-card` (numer, status, auto, termin, kwota, saldo > 0) z akcjami z mapy i paginacją.
      Sortowanie domyślne `-startAt`. Stan pusty z CTA do wyszukiwarki.

### 5. Szczegóły rezerwacji (`/konto/rezerwacje/:id`)

- [x] Nagłówek: numer, status, data utworzenia; akcje „Zapłać” / „Dopłać saldo” i „Anuluj rezerwację”.
- [x] Karty: przypisane auto (może różnić się od wybranego po zamianie, RB-28), termin i liczba dób, płatność i saldo
      oraz historia (komponenty `shared/ui/reservation` z CRS-22; historia po CRS-112).
- [x] Anulowanie: `ConfirmDialog` (ekran 12) z informacją o braku zwrotu płatności testowej (RB-23). Po sukcesie
      odświeżenie szczegółów i liczników.
- [x] 404 (cudza lub nieistniejąca rezerwacja): „Nie znaleziono rezerwacji” bez ujawniania, czy istnieje (WN-05).

### 6. Moje konto (`/konto`)

- [x] Formularz: imię, nazwisko, telefon (`PUT /api/auth/me`), e-mail tylko do odczytu. Błędy z serwera przez
      `applyServerErrors`. Po zapisie toast i powrót na `returnUrl`, jeśli przyszedł z rezerwacji.

## Testy

- [x] Podsumowanie: brak akceptacji regulaminu, 409 z powrotem do listy, utworzenie i przejście do szczegółów.
- [x] Płatność: podwójne kliknięcie wysyła jedno żądanie, saldo 0 pokazuje potwierdzenie, dopłata po karze.
- [x] Moje rezerwacje: zakładki i liczniki w URL, akcje według statusu.
- [x] Szczegóły: anulowanie z potwierdzeniem, 404, odświeżenie strony odtwarza widok z serwera.
- [x] Moje konto: zapis, błędy walidacji.

## Definition of Done

- Klient przechodzi: szczegóły auta → podsumowanie → rezerwacja → płatność → potwierdzenie → „Moje rezerwacje” →
  szczegóły; anulowanie i dopłata aktualizują status i saldo, także po odświeżeniu każdego kroku.
- Rezerwacje i płatność działają na prawdziwym backendzie, liczniki i edycja profilu na mocku do czasu CRS-112 i
  CRS-113.
- `lint`, `format:check`, `test`, `build` przechodzą; wygenerowany klient aktualny względem `main`.

## Realizacja

- Gałąź ma scalone CRS-27 (wejście ze szczegółów auta, `rental-period.ts`, logowanie z powrotem) i pliki wspólne z
  CRS-22 bez zmian (`reservation-actions.ts`, `shared/ui/reservation`, `list-query.ts`, `run-action.ts`).
- Po utworzeniu rezerwacji klient trafia na jej szczegóły (ekran 05) z numerem i „Przejdź do płatności”.
- Zakładki „Moje rezerwacje” dzielą listę `/mine` (do 100 pozycji) według grup statusów po stronie frontu, liczniki z
  draftu `mine/counts`; po CRS-112 filtr grupy przejdzie do API.
- Auto rezerwacji z katalogu dla jej terminu (`GET /api/catalog/cars/{id}`), historia ukryta do CRS-112.
- Telefon w sesji (`CurrentUser.phoneNumber`) jest opcjonalny, dopóki `GET /api/auth/me` go nie zwraca (CRS-113).
- `app-reservation-card` dostał slot `[cardActions]` na „Zapłać” i „Anuluj”.

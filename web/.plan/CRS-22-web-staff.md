# CRS-22: Panel pracownika – rezerwacje i obsługa wynajmu

**Gałąź:** `feature/CRS-22-web-staff` (od `feature/CRS-25-angular-app-skeleton`; po merge'u CRS-25 scalić `main`)
**Źródła:** zadanie „Panel pracownika: rezerwacje i obsługa wynajmu” na tablicy Scrum (Notion ma pierwszeństwo nad
planem), strona „Ekrany aplikacji” (pracownik 1–5 i 8), reguły biznesowe, Figma `02 · Pracownik`, etapy 4.2, 8A i 8C
planu.
**Zależy od:** CRS-25. Równolegle z CRS-27 i CRS-24.

## Zakres według Notion

- **Dashboard:** dzisiejsze odbiory i zwroty, aktywne wynajmy, ostrzeżenia o kolizjach (RB-27), rezerwacje z
  zaległym saldem (RB-30).
- **Rezerwacje:** lista z filtrami, szczegóły z historią, edycja notatek, anulowanie.
- **Wydanie i zwrot:** formularze (przebieg, poziom 0–100 % paliwa albo baterii zależnie od `fuelType`, notatka,
  ostrzeżenie o saldzie), akcje „Opóźniony zwrot” i „Nieodebrana”.
- **Zamiana auta:** dialog z listą aut zastępczych i komunikatem o anulowaniu, gdy zastępstwa brak.
- **Wydłużenie terminu:** formularz nowego terminu i kary z podglądem nowej ceny i salda.
- **Klienci:** lista z wyszukiwaniem i szczegóły klienta z rezerwacjami.

## Decyzje (Notion ma pierwszeństwo nad planem)

- **Bez `allowedActions`.** Żadne zadanie ani decyzja w Notion nie przewiduje tego pola. Przyciski akcji pokazujemy
  według statusu rezerwacji z maszyny stanów (RB-08, RB-09, RB-10, RB-16, RB-17, RB-22, RB-31), a backend rozstrzyga:
  409 (`Reservations.Cannot*`, `ReturnNotYetDue`, `NoShowTooEarly`) daje komunikat i przeładowanie. Mapa jest w jednym
  miejscu (krok 1), żeby nie rozpraszać reguł po widokach.
- **Bez globalnego wyszukiwania w topbarze.** Nie ma go w Notion, a opis Topbara w Figmie mówi „bez globalnego
  wyszukiwania”. To zadanie usuwa `GET /api/staff/search` z kontraktu roboczego i mocków (krok 7).

## Ekrany

| Ekran (Figma `02 · Pracownik`)    | Węzeł     | Trasa                                                                              |
| --------------------------------- | --------- | ---------------------------------------------------------------------------------- |
| 01 Dashboard                      | `54:2738` | `/panel`                                                                           |
| 02 Lista rezerwacji               | `54:3203` | `/panel/rezerwacje` (też `/panel/wydania` i `/panel/zwroty` jako widoki z filtrem) |
| 03 Szczegóły rezerwacji           | `55:969`  | `/panel/rezerwacje/:id`                                                            |
| 04 Wydanie samochodu              | `57:1794` | `/panel/rezerwacje/:id/wydanie`                                                    |
| 05 Zwrot samochodu                | `57:2020` | `/panel/rezerwacje/:id/zwrot`                                                      |
| 08 Lista klientów                 | `58:3051` | `/panel/klienci`                                                                   |
| Szczegóły klienta (brak w Figmie) | –         | `/panel/klienci/:id`                                                               |

Bez ekranów w Figmie, na komponentach Design Systemu: dialog zamiany auta, formularz wydłużenia terminu, szczegóły
klienta. Elementy makiet sprzeczne z regułami (dopłata za paliwo RB-24, ogólne „Zmień status”, stawka per auto RB-06,
„Nowa rezerwacja” przez pracownika) nie są implementowane.

## Stan API (24.11.2026)

| Obszar                                                                                                                   | Stan                      | Klient           |
| ------------------------------------------------------------------------------------------------------------------------ | ------------------------- | ---------------- |
| `GET /api/staff/dashboard` (`limit`), `GET /api/staff/conflicts`                                                         | gotowy (CRS-110, CRS-122) | `@api/generated` |
| `/api/staff/reservations` (lista, `counts`, szczegóły, notatki, anulowanie, wydanie, zwrot, `mark-late`, `mark-no-show`) | gotowy (CRS-106)          | `@api/generated` |
| `replacement-cars`, `replace-car`, `extend`                                                                              | gotowy (CRS-107)          | `@api/generated` |
| `/api/staff/customers` (lista, szczegóły)                                                                                | gotowy                    | `@api/generated` |
| Liczba i data ostatniej rezerwacji klienta                                                                               | rozszerzenie (CRS-113)    | po regeneracji   |
| Zaległość klienta i filtr `hasBalance`                                                                                   | rozszerzenie (CRS-118)    | po regeneracji   |

Dashboard i liczniki liczą „dziś” po stronie serwera (strefa biznesowa, CRS-122); front nie wysyła zakresu dat.

## Kroki

### 1. Wspólne dla rezerwacji (tworzy to zadanie, używa CRS-17)

- [x] `shared/util/reservations/reservation-actions.ts`: akcje dostępne w danym statusie dla pracownika (wydaj, zwrot,
      opóźniony zwrot, nieodebrana, anuluj, zamień auto, wydłuż) i dla klienta (zapłać przy saldzie > 0, anuluj przed
      wydaniem). Komentarze z numerami RB. Testy dla każdego statusu.
- [x] `shared/ui/reservation/`: historia operacji (`app-timeline` z etykietami `enums.ReservationEvent`, także zdarzenia
      bez zmiany statusu: zamiana auta, wydłużenie, płatność), karta płatności i salda (stawka, doby, cena, kara z
      powodem, wpłaty, saldo, RB-29, RB-30). Prezentacyjne, na modelu, nie na DTO.
- [x] Etykiety `enums.ReservationEvent` i `enums.HandoverKind` w `pl.json`.
- [x] Wzorzec listy: `shared/util/list/list-query.ts` z CRS-24 (jeśli nie ma go jeszcze w `main`, wziąć plik z gałęzi
      CRS-24 bez zmian, żeby uniknąć dwóch wersji).

### 2. Lista rezerwacji (`features/staff`)

- [x] Zakładki statusów z licznikami z `counts` (te same filtry wyszukiwania i terminu co lista). Widoki
      `/panel/wydania` (Potwierdzone, `toIssue`) i `/panel/zwroty` (Wydane i Opóźnione, `toReturn`).
- [x] Toolbar: wyszukiwarka (numer, imię, nazwisko, e-mail), zakres dat `from`/`to`. Tabela: numer, klient (awatar),
      pojazd, termin (`businessDate`), kwota, saldo, status, akcja „Szczegóły”. Sortowanie: `startAt`, `endAt`,
      `createdAt`, `number`, `totalPrice`.
- [x] Liczniki przy pozycjach sidebaru (Rezerwacje, Wydania, Zwroty) z `counts`, przez input `count` w `app-side-nav-item`
      (PanelLayout w core dostaje je z resource; core może korzystać z API).

### 3. Szczegóły rezerwacji

- [x] Karty: rezerwacja (numer, status, termin, utworzono), klient (z linkiem do szczegółów klienta), auto (rejestracja,
      przebieg), płatność i saldo, historia, protokoły wydania i zwrotu.
- [x] Notatki: `PATCH .../notes` (do 1000 znaków).
- [x] Akcje według mapy z kroku 1: anuluj (`ConfirmDialog`, RB-22), opóźniony zwrot (po terminie zwrotu), nieodebrana
      (najwcześniej godzinę po odbiorze, RB-16), wydaj i zwrot (przejście do formularzy), zamień auto, wydłuż.
- [x] **Zamiana auta** (RB-17, RB-27, RB-28): dialog z `replacement-cars` (ta sama kategoria i skrzynia, cena bez
      zmian). Pusta lista: komunikat, że zostaje anulowanie rezerwacji.
- [x] **Wydłużenie** (RB-17, RB-31, tylko „Opóźniony zwrot”): nowy termin zwrotu (tylko później i w przyszłości),
      opcjonalna kara z powodem (oba albo żadne). Podgląd: liczba dób i cena ze stawki zapisanej w rezerwacji
      (`dailyRate × doby`, RB-07) oraz saldo; wynik ostateczny z odpowiedzi API. Po sukcesie status wraca do
      „Samochód wydany”.

### 4. Wydanie i zwrot

- [x] Wspólny formularz protokołu (`ui/`): przebieg (podpowiedź z `car.mileage`), `app-level-slider` z etykietą paliwo
      albo bateria (`Electric`), notatka. Ostrzeżenie o saldzie > 0 (`app-alert`).
- [x] Wydanie (RB-09, RB-26): 409 `Reservations.CarStillRented` z akcją „Zamień auto”.
- [x] Zwrot (RB-10, RB-30): checkbox „wymaga serwisu” (`requiresService`), 409 `Reservations.InvalidReturnMileage`,
      zakończenie także przy niezerowym saldzie z widoczną zaległością.
- [x] Wejście na formularz przy złym statusie: przekierowanie do szczegółów z komunikatem. Po sukcesie toast i powrót
      do szczegółów.

### 5. Dashboard

- [x] Metryki (`app-metric-card`): odbiory dziś, zwroty dziś, aktywne wynajmy, stan floty (`fleet`: dostępne,
      zarezerwowane, wynajęte, opóźnione, niedostępne, w serwisie).
- [x] Sekcje z `count` i krótką listą (`limit`): odbiory i zwroty (linki do wydania i zwrotu), aktywne wynajmy,
      „Wymaga uwagi”: opóźnione zwroty, konflikty (`kind`: `BlockingRental`, `CarUnavailable`, `CarRetired`, z linkiem
      do zamiany auta), oczekujące płatności, zaległe salda. „Zobacz wszystkie” prowadzi do listy z filtrem.
- [x] Odświeżanie przy wejściu i przycisk „Odśwież”, bez pollingu.

### 6. Klienci

- [x] Lista z wyszukiwarką i sortowaniem (`lastName`, `firstName`, `email`). Kolumny liczby rezerwacji i zaległości po
      CRS-113 i CRS-118 (regeneracja klienta, bez zmian w kontrakcie roboczym).
- [x] Szczegóły klienta: dane kontaktowe i lista jego rezerwacji (`reservations`) z linkami do szczegółów w panelu. Bez
      edycji danych klienta (poza MVP).

### 7. Porządki w kontrakcie roboczym

- [x] Usunąć `GET /api/staff/search` z `api-draft/openapi.draft.yaml`, `staffSearchHandlers` z mocków i domenę
      `staffSearch`, zregenerować klienta, zaktualizować tabelę statusu w `.plan/README.md`.

## Testy

- [x] Mapa akcji dla wszystkich statusów (pracownik i klient).
- [x] Lista: zakładki z licznikami, filtry w URL.
- [x] Szczegóły: akcje według statusu, 409 z przeładowaniem, notatki.
- [x] Zamiana auta (lista, brak zastępstwa), wydłużenie (kara wymaga powodu, podgląd ceny).
- [x] Protokół: etykieta paliwo/bateria, „wymaga serwisu”, `InvalidReturnMileage`, `CarStillRented`.

## Definition of Done

- Pracownik przechodzi pełny cykl na prawdziwym backendzie: potwierdzona → wydanie → opóźniony zwrot → wydłużenie z
  karą → zwrot → „Zakończona” z widocznym saldem; konflikt rozwiązuje zamianą auta. Dashboard to odzwierciedla.
- `lint`, `format:check`, `test`, `build` przechodzą; wygenerowany klient aktualny względem `main`.

## Realizacja

- Mapa akcji: `shared/util/reservations/reservation-actions.ts` (pracownik i klient, testy dla każdego statusu).
  Warunki czasowe (godzina po odbiorze, po terminie zwrotu) rozstrzyga backend; 409 daje komunikat i przeładowanie.
- `shared/ui/reservation`: `app-reservation-history` (zdarzenia z detalami: nowy termin, kara, notatka) i
  `app-payment-summary` (stawka, doby, cena, kara, wpłaty, saldo).
- Widok „Zwroty” ma zakładki Wydane i Opóźnione: lista backendu filtruje po jednym statusie.
- Liczniki Wydań i Zwrotów w sidebarze z `GET /api/staff/reservations/counts`, odświeżane po każdej nawigacji.
- Rodzaj paliwa auta do etykiety paliwo/bateria z `GET /api/staff/cars/{id}` (szczegóły rezerwacji go nie mają).
- Podgląd wydłużenia jest szacunkiem (stawka z rezerwacji × doby); kwoty ostateczne z odpowiedzi API.
- Mock `/api/staff/customers` (domena `customers`) do testów i pracy bez backendu.

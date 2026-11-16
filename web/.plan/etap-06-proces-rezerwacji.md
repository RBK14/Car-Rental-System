# Etap 6: Proces rezerwacji i płatność testowa

**Zadanie:** CRS-17 · gałąź `feature/CRS-17-booking-payment`

**Cel:** wieloetapowy proces od danych klienta do potwierdzenia płatności, odporny na odświeżenie strony i
wielokrotne kliknięcia (WN-07, WN-10).
**Zależności:** etap 5. **API:** mock (`PUT /api/auth/me`, `POST /api/reservations`, `GET /api/reservations/{id}`,
`POST /api/reservations/{id}/pay`, `POST /api/reservations/{id}/cancel`; CRS-11, CRS-105, CRS-112, CRS-113).

## Ekrany

| Krok | Ekran                                  | Figma node | Trasa                                    |
| ---- | -------------------------------------- | ---------- | ---------------------------------------- |
| 1    | Klient 04 Dane kierowcy (dane klienta) | `25:973`   | `/rezerwacja/dane?auto=&od=&do=`         |
| 2    | Klient 05 Podsumowanie rezerwacji      | `25:1255`  | `/rezerwacja/podsumowanie?auto=&od=&do=` |
| 3    | Klient 06 Rezerwacja oczekująca        | `25:1511`  | `/rezerwacja/:id`                        |
| 4    | Klient 07 Płatność testowa             | `25:1707`  | `/rezerwacja/:id/platnosc`               |
| 5    | Klient 08 Potwierdzenie płatności      | `25:1936`  | `/rezerwacja/:id/potwierdzenie`          |

## Ustalenia z dokumentacji, które zmieniają makiety

Z „Architektura i decyzje techniczne” i rejestru decyzji w Notion:

- **Bez danych prawa jazdy, daty urodzenia i adresu.** Rezerwacja nie przechowuje kierowcy. Dane klienta to imię,
  nazwisko i telefon z konta (`GET /api/auth/me`), które klient może poprawić (`PUT /api/auth/me`, CRS-113).
- **Rezerwacja wymaga logowania** (WF-05, UC-06). „Kontynuuj jako gość” znika z ekranu logowania.
- **Akceptacja regulaminu** jest wymagana przy tworzeniu rezerwacji (`termsAccepted`), w tym zasada „lub podobny”:
  rezerwacja gwarantuje kategorię i skrzynię biegów, a nie egzemplarz (RB-28).
- **Płatność to sam przycisk „Zapłać”**, bez formularza karty i ID transakcji. Płaci saldo (RB-29); ponowne kliknięcie
  przy saldzie 0 nic nie robi (RB-20).
- **Bez „Opłać w ciągu 30 minut”** (RB-21: brak wygasania) i bez „Środki wrócą na kartę” (RB-23: brak zwrotu).
- **Numer rezerwacji** w formacie `R-2026-000123`.

## Kluczowa decyzja: gdzie żyje stan

- **Przed utworzeniem rezerwacji** (kroki 1–2) auto i termin są w query params. Formularz danych klienta zapisuje je od
  razu na koncie (`PUT /api/auth/me`), więc nie ma czego trzymać w `sessionStorage`.
- **Po utworzeniu** (kroki 3–5) jedynym źródłem prawdy jest serwer (`GET /api/reservations/{id}`). Trasy zawierają
  `:id`, więc każdy krok można odświeżyć lub otworzyć z linku, a widok wynika ze statusu i salda, nie z historii
  nawigacji.
- Guardy kroków: brak auta lub terminu w kroku 1–2 cofa do katalogu. Rezerwacja z saldem 0 na stronie płatności
  przekierowuje na potwierdzenie.

## Zakres

### 6.1 Wspólne

- [ ] Trasa-rodzic `/rezerwacja` z `authGuard` i layoutem kroków: `app-page-header` + `app-stepper` (krok z trasy przez
      `data`) + kolumna z `app-booking-summary`.
- [ ] `BookingSummary` po prawej: auto, termin, stawka, doby, suma. Przed utworzeniem z ceny w katalogu
      (`GET /api/catalog/cars/{id}?from&to`), po utworzeniu z rezerwacji (stawka zapisana, RB-07), z saldem.

### 6.2 Krok 1: Dane klienta

- [ ] Formularz: imię, nazwisko, telefon (wypełnione z `AuthStore`), e-mail tylko do odczytu. Zapis przez
      `PUT /api/auth/me` i odświeżenie `AuthStore`. Walidacja jak przy rejestracji, błędy z serwera przez
      `applyServerErrors`.

### 6.3 Krok 2: Podsumowanie

- [ ] Karty: pojazd i termin (z informacją „lub podobny”, RB-28), dane klienta, alert o zasadach (brak wygasania
      RB-21, anulowanie RB-08).
- [ ] Checkbox akceptacji regulaminu z linkiem do strony regulaminu (WF-05; strony nie ma w Figmie).
- [ ] „Potwierdź rezerwację” wywołuje `POST /api/reservations` (`carId`, `startAt`, `endAt`, `termsAccepted`), a sukces
      prowadzi do `/rezerwacja/:id`.
- [ ] **409 `Reservations.Overlap`** (termin zajęty w międzyczasie, RB-04) i **409 `Reservations.CarUnavailable`**:
      czytelny komunikat + powrót do listy z tym samym terminem. Przycisk zablokowany podczas żądania.

### 6.4 Krok 3: Rezerwacja oczekująca

- [ ] Status „Oczekuje na płatność”, numer rezerwacji (RB-05), kwota, szczegóły.
- [ ] „Przejdź do płatności” i „Anuluj rezerwację” (`ConfirmDialog`, RB-08). Widoczność akcji z `allowedActions`.

### 6.5 Krok 4: Płatność testowa

- [ ] Kwota do zapłaty (saldo) i alert „Płatność testowa – środki nie zostaną pobrane”. Bez formularza karty.
- [ ] „Zapłać”: `POST /api/reservations/{id}/pay`, przycisk zablokowany do odpowiedzi. Ponowienie (podwójne
      kliknięcie, błąd sieci) jest bezpieczne, bo backend przy saldzie 0 zwraca 200 bez zmian (RB-20, WN-10).
- [ ] Po sukcesie przejście do potwierdzenia.

### 6.6 Krok 5: Potwierdzenie

- [ ] Status „Potwierdzona” (RB-25), szczegóły, karta „Co dalej”, przyciski „Moje rezerwacje” i „Strona główna”.
- [ ] Focus na nagłówku sukcesu i komunikat dla czytników (`LiveAnnouncer`).

### 6.7 Mock

- [x] `reservations-handlers.ts`: tworzenie z ponownym sprawdzeniem dostępności (`Reservations.Overlap`), akceptacja
      regulaminu, numer `R-RRRR-NNNNNN`, płatność salda (saldo 0 → bez zmian), anulowanie zwalnia termin (RB-23).
- [x] `accountExtrasHandlers`: `PUT /api/auth/me`.

## Testy

- [ ] Dane klienta: zapis profilu, błędy walidacji z serwera.
- [ ] Płatność: podwójne kliknięcie wysyła jedno żądanie, ponowienie przy saldzie 0 daje sukces.
- [ ] Podsumowanie: brak akceptacji regulaminu, obsługa 409.
- [ ] Odświeżenie na krokach 3–5 odtwarza widok z serwera.

## Definition of Done

- Pełna ścieżka od „Zarezerwuj” do „Potwierdzona” działa na mocku, także po odświeżeniu każdego kroku.
- Brak możliwości podwójnej rezerwacji lub płatności z UI.

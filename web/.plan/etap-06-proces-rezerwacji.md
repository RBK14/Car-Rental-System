# Etap 6: Proces rezerwacji i płatność testowa

**Zadanie:** CRS-17 · gałąź `feature/CRS-17-booking-payment`

**Cel:** wieloetapowy proces od danych kierowcy do potwierdzenia płatności, odporny na odświeżenie strony i
wielokrotne kliknięcia (WN-07, WN-10).
**Zależności:** etap 5. **API:** mock (`POST /api/reservations`, `GET /api/reservations/{id}`,
`POST /api/reservations/{id}/payment`, `POST /api/reservations/{id}/cancel`).

## Ekrany

| Krok | Ekran                             | Figma node | Trasa                                     |
| ---- | --------------------------------- | ---------- | ----------------------------------------- |
| 1    | Klient 04 Dane kierowcy           | `25:973`   | `/rezerwacja/dane-kierowcy?auto=&od=&do=` |
| 2    | Klient 05 Podsumowanie rezerwacji | `25:1255`  | `/rezerwacja/podsumowanie?auto=&od=&do=`  |
| 3    | Klient 06 Rezerwacja oczekująca   | `25:1511`  | `/rezerwacja/:id`                         |
| 4    | Klient 07 Płatność testowa        | `25:1707`  | `/rezerwacja/:id/platnosc`                |
| 5    | Klient 08 Potwierdzenie płatności | `25:1936`  | `/rezerwacja/:id/potwierdzenie`           |

## Kluczowa decyzja: gdzie żyje stan

- **Przed utworzeniem rezerwacji** (kroki 1–2) stan to auto, termin i dane kierowcy. Auto i termin są w query params,
  dane kierowcy w `BookingDraftStore` (providowany na trasie-rodzicu `/rezerwacja`), zapisywane w `sessionStorage`,
  żeby odświeżenie strony nie gubiło formularza.
- **Po utworzeniu** (kroki 3–5) jedynym źródłem prawdy jest serwer (`GET /api/reservations/{id}`). Trasy zawierają
  `:id`, więc każdy krok można odświeżyć lub otworzyć z linku, a widok wynika ze statusu rezerwacji, nie z historii
  nawigacji.
- Guardy kroków: brak auta lub terminu w kroku 1–2 cofa do katalogu. Rezerwacja już `Confirmed` na stronie płatności
  przekierowuje na potwierdzenie.

## Zakres

### 6.1 Wspólne

- [ ] Trasa-rodzic `/rezerwacja` z `authGuard` (lub dostępem gościa według pytania 7) i layoutem kroków: `app-page-header` + `app-stepper` (krok z trasy przez `data`) + kolumna z `app-booking-summary`.
- [ ] `BookingSummary` po prawej: auto, termin, stawka, doby, suma. Przed utworzeniem z wyceny katalogu, po utworzeniu
      z rezerwacji (cena zamrożona, RB-07).

### 6.2 Krok 1: Dane kierowcy

- [ ] Formularz według makiety: imię, nazwisko, e-mail, telefon, data urodzenia, adres; prawo jazdy: numer, data
      wydania; zgody (regulamin wymagany, RODO). Imię, nazwisko, e-mail i telefon wypełnione z `AuthStore`.
- [ ] Walidatory: wymagane, e-mail, telefon, pełnoletność (do potwierdzenia), data wydania prawa jazdy nie w
      przyszłości.
- [ ] **Zależne od pytania 1:** gdzie backend przechowa dane kierowcy. Kontrakt `driver` w `POST /api/reservations`
      do uzgodnienia, ewentualnie zmniejszenie formularza.

### 6.3 Krok 2: Podsumowanie

- [ ] Karty: pojazd i termin, kierowca (`app-key-value`), alert o zasadach (brak automatycznego wygaśnięcia RB-21,
      anulowanie RB-08).
- [ ] „Potwierdź rezerwację” wywołuje `POST /api/reservations`, a sukces prowadzi do `/rezerwacja/:id`.
- [ ] **409 konflikt terminu** (RB-04: termin zajęty w międzyczasie): czytelny komunikat + powrót do listy z tym samym
      terminem. Przycisk zablokowany podczas żądania, żeby nie wysłać dwóch rezerwacji.

### 6.4 Krok 3: Rezerwacja oczekująca

- [ ] Status „Oczekuje na płatność”, numer rezerwacji (RB-05), kwota, szczegóły.
- [ ] „Przejdź do płatności” i „Anuluj rezerwację” (`ConfirmDialog`, RB-08). Widoczność akcji z `allowedActions`.

### 6.5 Krok 4: Płatność testowa

- [ ] Wizualizacja karty + formularz (numer, ważność, CVC, właściciel) z maskami i walidacją formatu **tylko po stronie
      frontu**. Dane karty nie są wysyłane do API (symulacja, bez danych wrażliwych). Alert „Płatność testowa – środki
      nie zostaną pobrane”.
- [ ] „Zapłać”: `POST /api/reservations/{id}/payment` z nagłówkiem `Idempotency-Key` (UUID generowany raz na wejście
      na stronę i trzymany w `sessionStorage` dla tej rezerwacji). Przycisk zablokowany do odpowiedzi. Ponowne
      kliknięcie lub ponowienie po błędzie sieci używa tego samego klucza (RB-20, WN-10).
- [ ] Odpowiedź „już opłacona” (rezerwacja `Confirmed`) traktujemy jak sukces, nie błąd.

### 6.6 Krok 5: Potwierdzenie

- [ ] Status „Potwierdzona” (RB-25), szczegóły, karta „Co dalej”, przyciski „Moje rezerwacje” i „Strona główna”.
- [ ] Focus na nagłówku sukcesu i komunikat dla czytników (`LiveAnnouncer`).

### 6.7 Mock

- [ ] `reservations.handlers.ts`: tworzenie z ponownym sprawdzeniem dostępności (409), numer rezerwacji, płatność
      idempotentna po `Idempotency-Key` (drugi raz zwraca ten sam wynik), anulowanie zwalnia termin (RB-23).

## Testy

- [ ] `BookingDraftStore`: zapis i odczyt `sessionStorage`, czyszczenie po utworzeniu rezerwacji.
- [ ] Płatność: podwójne kliknięcie wysyła jedno żądanie, ponowienie używa tego samego klucza, „już opłacona” daje
      sukces.
- [ ] Podsumowanie: obsługa 409.
- [ ] Odświeżenie na krokach 3–5 odtwarza widok z serwera.

## Definition of Done

- Pełna ścieżka od „Zarezerwuj” do „Potwierdzona” działa na mocku, także po odświeżeniu każdego kroku.
- Brak możliwości podwójnej rezerwacji lub płatności z UI.

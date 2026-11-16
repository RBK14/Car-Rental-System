# Etap 7: Panel klienta

**Zadanie:** CRS-17 · gałąź `feature/CRS-17-booking-payment`

**Cel:** klient widzi tylko własne rezerwacje (WN-05), ich historię i może anulować rezerwację przed wydaniem auta
(RB-08).
**Zależności:** etap 3 (można zacząć równolegle z 5 i 6; wspólne są komponenty statusów i karty rezerwacji).
**API:** mock (`GET /api/reservations`, `GET /api/reservations/{id}`, `POST /api/reservations/{id}/cancel`).

## Ekrany

| Ekran                                  | Figma node | Trasa                   |
| -------------------------------------- | ---------- | ----------------------- |
| Klient 11 Moje rezerwacje              | `26:1886`  | `/konto/rezerwacje`     |
| Klient 12 Szczegóły rezerwacji klienta | `26:2135`  | `/konto/rezerwacje/:id` |

## Zakres

### 7.1 Moje rezerwacje

- [ ] Zakładki z makiety (np. Aktywne, Historia, Wszystkie) zmapowane na `scope` w query params.
- [ ] Sekcja aktywnych (`PendingPayment`, `Confirmed`, `CarIssued`, `LateReturn`) i historii (`Completed`,
      `Cancelled`, `NoShow`) z `app-reservation-card`: numer, auto, termin, kwota, status, akcje kontekstowe
      („Zapłać” dla oczekującej, „Szczegóły”).
- [ ] Paginacja lub „Pokaż więcej” dla historii.
- [ ] Przycisk „Nowa rezerwacja” prowadzi do katalogu.
- [ ] Stan pusty z CTA do wyszukiwarki.

### 7.2 Szczegóły rezerwacji

- [ ] Nagłówek: numer, status, data utworzenia. Akcje: „Zapłać” (dla `PendingPayment` prowadzi do
      `/rezerwacja/:id/platnosc`) i „Anuluj rezerwację”.
- [ ] Karty: pojazd (zdjęcie, specyfikacja), termin (odbiór, zwrot, liczba dób), kierowca.
- [ ] Prawa kolumna: timeline statusów z `ReservationHistory` (`app-timeline`: Done, Current, Upcoming według
      głównego przebiegu z dokumentacji), płatność (stawka, doby, suma, status płatności), alert z zasadami anulowania.
- [ ] Anulowanie: `ConfirmDialog` z informacją, że płatność testowa nie jest zwracana (RB-23). Po sukcesie odświeżenie
      szczegółów. Akcja widoczna tylko gdy w `allowedActions` (bez liczenia reguły na froncie).
- [ ] 404 lub 403 (cudza rezerwacja) daje stronę „Nie znaleziono rezerwacji” bez ujawniania, czy istnieje.

### 7.3 Wspólne z etapem 8

- [ ] `features/account/data-access/reservation-mapper.ts` mapuje DTO na model z typami statusów. Komponenty
      wyświetlające (timeline, karta pojazdu, karta terminu) trzymamy w `shared/ui/reservation/`, jeśli panel
      pracownika używa tych samych. Bez importów między feature'ami.

### 7.4 Mock

- [ ] Rezerwacje przypisane do zalogowanego użytkownika mocka, różne statusy w fixture'ach (każdy status co najmniej raz).

## Testy

- [ ] Podział aktywne/historia, zakładki w URL.
- [ ] Anulowanie: potwierdzenie, odświeżenie statusu, ukrycie akcji, gdy brak jej w `allowedActions`.

## Definition of Done

- Klient przechodzi z potwierdzenia płatności (etap 6) do listy i szczegółów, a anulowanie aktualizuje status i timeline.

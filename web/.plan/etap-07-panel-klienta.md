# Etap 7: Panel klienta

**Zadanie:** CRS-17 · gałąź `feature/CRS-17-booking-payment`

**Cel:** klient widzi tylko własne rezerwacje (WN-05), ich historię i saldo, dopłaca zaległość i może anulować
rezerwację przed wydaniem auta (RB-08, RB-29).
**Zależności:** etap 3 (można zacząć równolegle z 5 i 6; wspólne są komponenty statusów i karty rezerwacji).
**API:** mock (`GET /api/reservations/mine`, `GET /api/reservations/mine/counts`, `GET /api/reservations/{id}`,
`POST /api/reservations/{id}/pay`, `POST /api/reservations/{id}/cancel`; CRS-105, CRS-112).

## Ekrany

| Ekran                                  | Figma node | Trasa                   |
| -------------------------------------- | ---------- | ----------------------- |
| Klient 11 Moje rezerwacje              | `26:1886`  | `/konto/rezerwacje`     |
| Klient 12 Szczegóły rezerwacji klienta | `26:2135`  | `/konto/rezerwacje/:id` |

## Zakres

### 7.1 Moje rezerwacje

- [ ] Zakładki Aktywne, Historia, Anulowane z licznikami z `GET /api/reservations/mine/counts`, zmapowane na `group`
      w query params (`Active`: oczekujące, potwierdzone, wydane, opóźnione; `History`: zakończone i nieodebrane;
      `Cancelled`).
- [ ] Lista z `app-reservation-card`: numer, auto, termin, kwota, status, saldo (gdy > 0) i akcje z `allowedActions`
      („Zapłać”, „Anuluj”) oraz „Szczegóły”. Paginacja.
- [ ] Przycisk „Nowa rezerwacja” prowadzi do katalogu. Stan pusty z CTA do wyszukiwarki.

### 7.2 Szczegóły rezerwacji

- [ ] Nagłówek: numer, status, data utworzenia. Akcje z `allowedActions`: „Zapłać” (saldo > 0, także dopłata po
      wydłużeniu terminu z karą, RB-29) i „Anuluj rezerwację”.
- [ ] Karty: przypisane auto (może różnić się od wybranego po zamianie, RB-28), termin (odbiór, zwrot, liczba dób).
- [ ] Prawa kolumna: historia operacji z `history` (`app-timeline`; zdarzenia także bez zmiany statusu: zamiana auta,
      wydłużenie terminu, kara), płatność (stawka, doby, cena, kara z powodem, wpłaty, saldo).
- [ ] Anulowanie: `ConfirmDialog` z informacją, że płatność testowa nie jest zwracana (RB-23). Po sukcesie odświeżenie
      szczegółów i liczników.
- [ ] 404 (cudza rezerwacja) daje stronę „Nie znaleziono rezerwacji” bez ujawniania, czy istnieje.

### 7.3 Wspólne z etapem 8

- [ ] `features/account/data-access/reservation-mapper.ts` mapuje DTO na model z typami statusów. Komponenty
      wyświetlające (timeline, karta pojazdu, karta płatności i salda) trzymamy w `shared/ui/reservation/`, bo panel
      pracownika używa tych samych. Bez importów między feature'ami.

### 7.4 Mock

- [x] Rezerwacje we wszystkich statusach, w tym zakończona z karą i zaległym saldem; grupy, liczniki, płatność salda.

## Testy

- [ ] Zakładki i liczniki, `group` w URL.
- [ ] Anulowanie i dopłata: potwierdzenie, odświeżenie statusu i salda, ukrycie akcji, gdy brak jej w `allowedActions`.

## Definition of Done

- Klient przechodzi z potwierdzenia płatności (etap 6) do listy i szczegółów, a anulowanie i dopłata aktualizują status,
  saldo i historię.

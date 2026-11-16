# Etap 8: Panel pracownika

**Zadanie:** CRS-22 (8A rezerwacje, 8C dashboard) · gałąź `feature/CRS-22-staff-rentals`; CRS-24 (8B flota) · gałąź `feature/CRS-24-management-screens`

**Cel:** operacyjna obsługa wypożyczalni: rezerwacje, wydania, zwroty i flota. Administrator ma dostęp do wszystkich
ekranów pracownika (RB-18).
**Zależności:** etap 4 (wzorce listy i formularza, layout panelu). Klienci (Pracownik 08) są już w etapie 4.
**API:** mock (`/api/staff/dashboard`, `/api/staff/reservations/*`, `/api/staff/cars/*`, słowniki floty: odczyt `/api/admin/makes|models|equipment` i `/api/staff/categories`).

Etap jest duży, więc dzielimy go na trzy niezależne części: **8A rezerwacje** i **8C dashboard** (CRS-22) oraz
**8B flota** (CRS-24). Dashboard robimy na końcu, bo agreguje dane z A i B; do czasu merge'u floty korzysta z mocka.

## Ekrany

| Część | Ekran                             | Figma node | Trasa                                   |
| ----- | --------------------------------- | ---------- | --------------------------------------- |
| 8C    | Pracownik 01 Dashboard            | `27:276`   | `/panel`                                |
| 8A    | Pracownik 02 Lista rezerwacji     | `27:816`   | `/panel/rezerwacje`                     |
| 8A    | Pracownik 03 Szczegóły rezerwacji | `27:1382`  | `/panel/rezerwacje/:id`                 |
| 8A    | Pracownik 04 Wydanie samochodu    | `28:1157`  | `/panel/rezerwacje/:id/wydanie`         |
| 8A    | Pracownik 05 Zwrot samochodu      | `28:1454`  | `/panel/rezerwacje/:id/zwrot`           |
| 8B    | Pracownik 06 Lista samochodów     | `28:1736`  | `/panel/flota`                          |
| 8B    | Pracownik 07 Zarządzanie flotą    | `29:1851`  | `/panel/flota/nowy`, `/panel/flota/:id` |

## 8A: Rezerwacje (CRS-22)

### Lista rezerwacji

- [ ] Zakładki statusów z makiety (6 zakładek, np. Wszystkie, Oczekujące, Potwierdzone, Wydane, Opóźnione, Zakończone)
      zmapowane na `status[]` w URL.
- [ ] Toolbar: wyszukiwarka (numer, klient, rejestracja), zakres dat, kategoria. Tabela: numer, klient (komórka User),
      pojazd (komórka Vehicle), termin, kwota, status (Badge), akcje. Wzorzec listy z etapu 4.

### Szczegóły rezerwacji

- [ ] Dane rezerwacji, klienta, pojazdu, terminu i płatności, timeline z `ReservationHistory` (kto i kiedy, RB-19),
      protokoły wydania i zwrotu (przebieg, paliwo/bateria, notatka).
- [ ] **Notatki** (RB-17): edycja inline z `version`. 409 `ConcurrentModification` daje komunikat „Rezerwacja została
      zmieniona przez kogoś innego” + przeładowanie.
- [ ] **Akcje według `allowedActions`:** wydaj (→ trasa wydania), przyjmij zwrot (→ trasa zwrotu), oznacz opóźniony
      zwrot, oznacz nieodebraną, anuluj (RB-22, z powodem, `ConfirmDialog`). Front nie wylicza dostępności akcji.
- [ ] Brak edycji terminu, auta i ceny (RB-17). Pola tylko do odczytu.

### Wydanie i zwrot

- [ ] Wspólny formularz protokołu (`HandoverForm` w `ui/`): przebieg (liczba, nie mniejszy niż przy poprzednim
      protokole lub w aucie), poziom paliwa/baterii (`app-level-slider`, etykieta zależna od `FuelType`: elektryczne →
      bateria), notatka (opcjonalna; przy zwrocie stan pojazdu).
- [ ] Pasek z rezerwacją (Card / Rezerwacja / Strip) i podsumowanie po prawej.
- [ ] Wydanie tylko dla `Confirmed` (RB-09), zwrot dla `CarIssued` i `LateReturn` (RB-10). Wejście na trasę przy złym
      statusie przekierowuje do szczegółów z komunikatem (guard na podstawie danych rezerwacji).
- [ ] Po sukcesie: toast, powrót do szczegółów, odświeżony status i timeline.

## 8B: Flota (CRS-24)

### Lista samochodów

- [ ] Metryki (Wszystkie, Dostępne, W wynajmie, Niedostępne) z odpowiedzi listy lub osobnego pola.
- [ ] Tabela: pojazd (zdjęcie, marka i model, rejestracja), kategoria, skrzynia, paliwo, przebieg, status
      (**wyliczony**, pytanie 4), akcje. Filtry: status, kategoria, wyszukiwarka.

### Zarządzanie flotą (dodawanie i edycja)

- [ ] Formularz: rejestracja, marka → model (select zależny, `linkedSignal` resetujący model po zmianie marki),
      kategoria, skrzynia, napęd, paliwo, miejsca, przebieg, wyposażenie (checkboxy), zdjęcie (upload z podglądem,
      walidacja typu i rozmiaru).
- [ ] Edycja z `version` i obsługą 409. Wykrywanie niezapisanych zmian (`CanDeactivate` guard z potwierdzeniem).
- [ ] Zmiana statusu: Dostępny ↔ Niedostępny (opcjonalny powód, np. „serwis”, RB-11) i Wycofany (potwierdzenie,
      nieodwracalne lub do decyzji). Historia statusów (`CarStatusHistory`) w prawej kolumnie.
- [ ] Wycofanie lub niedostępność auta z przyszłymi rezerwacjami: komunikat błędu z backendu (409) wyświetlony czytelnie.

## 8C: Dashboard (CRS-22)

- [ ] Metryki: dzisiejsze odbiory, dzisiejsze zwroty, aktywne wynajmy, dostępne pojazdy (`app-metric-card`).
- [ ] Karty: odbiory i zwroty na dziś (lista z linkami do wydania i zwrotu), stan floty (rozkład statusów), „Uwaga”
      (opóźnione zwroty, nieodebrane). Pozycje linkują do szczegółów rezerwacji.
- [ ] Odświeżanie przy wejściu na stronę + przycisk „Odśwież”. Bez pollingu w MVP.

## Mock

- [ ] Handlery `staff-reservations`, `staff-cars` i `staff-dashboard` na wspólnym `src/mocks/db`. Przejścia statusów
      według reguł z dokumentacji (`rules/reservation-transitions.ts`), `allowedActions` liczone w mocku, `version`
      zwiększany przy każdej zmianie, symulacja 409.

## Testy

- [ ] Akcje rezerwacji: widoczność z `allowedActions`, potwierdzenia, obsługa 409.
- [ ] Formularz protokołu: walidacja przebiegu, etykieta paliwo/bateria.
- [ ] Formularz auta: zależny select marka → model, `CanDeactivate`, upload.

## Definition of Done

- Pracownik przechodzi pełny cykl na mocku: rezerwacja potwierdzona → wydanie → (opóźniony zwrot) → zwrot →
  „Zakończona”, a dashboard i lista floty odzwierciedlają zmiany.

# Etap 8: Panel pracownika

**Zadanie:** CRS-22 (8A rezerwacje, 8C dashboard i wyszukiwanie) · gałąź `feature/CRS-22-staff-rentals`; CRS-24 (8B flota) · gałąź `feature/CRS-24-management-screens`

**Cel:** operacyjna obsługa wypożyczalni: rezerwacje, wydania, zwroty, kolizje, zamiana auta, wydłużenie terminu i
flota. Administrator ma dostęp do wszystkich ekranów pracownika (RB-18).
**Zależności:** etap 4 (wzorce listy i formularza, layout panelu). Klienci (Pracownik 08) są już w etapie 4.
**API:** mock według zadań CRS-103, CRS-106, CRS-107, CRS-109, CRS-110, CRS-111, CRS-114: `/api/staff/dashboard`,
`/api/staff/search`, `/api/staff/reservations/*` (z `counts`), `/api/staff/conflicts`, `/api/staff/cars/*` (z
`summary` i `upcoming-reservations`), odczyt słowników `/api/admin/makes|models|equipment` i `/api/staff/categories`.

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

Bez ekranów w Figmie (rejestr decyzji w Notion), do zaprojektowania w ramach etapu na komponentach Design Systemu:
dialog zamiany auta z listą aut zastępczych (UC-19, RB-27), formularz wydłużenia terminu z karą i podglądem ceny
(UC-20), akcje „Opóźniony zwrot” i „Nieodebrana” (RB-16), saldo i zaległość (RB-29, RB-30).

Makieta zawiera elementy sprzeczne z ustaleniami, których nie implementujemy: dopłata za paliwo przy zwrocie (RB-24),
ogólne „Zmień status” (osobne operacje), „Termin i samochód nie podlegają edycji” (RB-17 dopuszcza zamianę i
wydłużenie), paliwo jako „Rezerwa–Pełny” (zapis 0–100 %), stawka dobowa per auto (RB-06), kolumna „Punkt” (RB-12),
checklista wydania, „Nowa rezerwacja” przez pracownika.

## 8A: Rezerwacje (CRS-22)

### Lista rezerwacji

- [ ] Zakładki statusów z licznikami z `GET /api/staff/reservations/counts`, zmapowane na `status[]` w URL. Te same
      liczniki w pasku bocznym (Rezerwacje, Wydania dziś, Zwroty dziś).
- [ ] Toolbar: wyszukiwarka (numer, imię, nazwisko, e-mail klienta), zakres dat. Tabela: numer, klient (komórka User),
      pojazd (komórka Vehicle), termin, kwota, saldo, status (Badge), akcje. Wzorzec listy z etapu 4.

### Szczegóły rezerwacji

- [ ] Dane rezerwacji, klienta, przypisanego auta, terminu; płatności (stawka zapisana, cena, kara z powodem, wpłaty,
      saldo, RB-29, RB-30); historia operacji (kto i kiedy, RB-19, także zamiana auta i wydłużenie); protokoły wydania i
      zwrotu.
- [ ] **Notatki** (RB-17): `PATCH .../notes` z `version`. 409 `ConcurrentModification` daje komunikat + przeładowanie.
- [ ] **Akcje według `allowedActions`:** wydaj, przyjmij zwrot, opóźniony zwrot (`mark-late`, po terminie zwrotu),
      nieodebrana (`mark-no-show`, najwcześniej godzinę po starcie, RB-16), anuluj (RB-22, z powodem), zamień auto,
      wydłuż termin. Front nie wylicza dostępności akcji.
- [ ] **Zamiana auta** (RB-17, RB-27, RB-28): dialog z `GET .../replacement-cars` (wolne auta tej samej kategorii i
      skrzyni), `POST .../replace-car`. Cena się nie zmienia.
- [ ] **Wydłużenie terminu** (RB-17, RB-24, RB-31): tylko w „Opóźniony zwrot”; nowy termin zwrotu (tylko później),
      podgląd ceny z zapisanej stawki (`dailyRate` z odpowiedzi, wynik z API po zapisie), opcjonalna kara z powodem,
      `POST .../extend`. Po sukcesie status wraca do „Samochód wydany”.

### Wydanie i zwrot

- [ ] Wspólny formularz protokołu (`HandoverForm` w `ui/`): przebieg (podpowiedź: `carMileage`, ostatni odczyt),
      poziom paliwa lub baterii 0–100 % (`app-level-slider`, etykieta zależna od `FuelType`), notatka.
- [ ] Wydanie (RB-09, RB-26): 409 `Reservations.CarStillRented`, gdy auto jest jeszcze w wynajmie – komunikat z akcją
      „Zamień auto”.
- [ ] Zwrot (RB-10, RB-30): przebieg nie mniejszy niż przy wydaniu (`Reservations.MileageBelowIssue`), stan pojazdu w
      notatce, checkbox „wymaga serwisu” (`needsService`, auto staje się Niedostępne – serwis). Zakończenie także przy
      niezerowym saldzie, z widoczną zaległością.
- [ ] Wejście na trasę przy złym statusie przekierowuje do szczegółów z komunikatem.
- [ ] Po sukcesie: toast, powrót do szczegółów, odświeżony status i historia.

## 8B: Flota (CRS-24)

### Lista samochodów

- [ ] Kafelki z `GET /api/staff/cars/summary`: wszystkie, dostępne, w wynajmie, niedostępne (w tym w serwisie).
- [ ] Tabela: pojazd (zdjęcie, marka i model, rejestracja), kategoria, skrzynia, paliwo, miejsca, przebieg, status
      wyliczany (Zarezerwowany, Wynajęty, Opóźniony zwrot obok statusów ręcznych, CRS-111), akcje. Filtry: status,
      kategoria, wyszukiwarka.

### Zarządzanie flotą (dodawanie i edycja)

- [ ] Formularz: rejestracja, marka → model ze słowników (`linkedSignal` resetujący model po zmianie marki), kategoria
      (`/api/staff/categories`), skrzynia, napęd, paliwo, miejsca, przebieg, wyposażenie ze słownika (checkboxy),
      zdjęcie (`POST .../photo`, podgląd, walidacja typu i rozmiaru). Bez pól spoza MVP (rok, VIN, bagażnik, stawka per
      auto).
- [ ] Edycja z `version` i obsługą 409 (`Fleet.DuplicateRegistration`, `Fleet.ConcurrentModification`). Wykrywanie
      niezapisanych zmian (`CanDeactivate`).
- [ ] Zmiana statusu: Dostępny ↔ Niedostępny (opcjonalny powód, np. „serwis”, RB-11) i Wycofany. Przed zmianą na
      Niedostępny/Wycofany ostrzeżenie z listą przyszłych rezerwacji (`GET .../upcoming-reservations`). Historia
      statusów w prawej kolumnie.

## 8C: Dashboard i wyszukiwanie (CRS-22)

- [ ] Metryki: dzisiejsze odbiory, dzisiejsze zwroty, aktywne wynajmy, stan floty (`app-metric-card`).
- [ ] Karty: odbiory i zwroty na dziś (z linkami do wydania i zwrotu), stan floty, „Wymaga uwagi” z powodem
      (`LateReturn`, `Conflict`, `PendingPayment`, `OutstandingBalance`). Kolizje (RB-27) z `GET /api/staff/conflicts`
      linkują do zamiany auta.
- [ ] Globalne wyszukiwanie w górnym pasku (`GET /api/staff/search?q`): wyniki pogrupowane na rezerwacje, klientów i
      auta, nawigacja klawiaturą.
- [ ] Odświeżanie przy wejściu na stronę + przycisk „Odśwież”. Bez pollingu w MVP.

## Mock

- [x] `staff-reservations-handlers.ts` i `fleet-handlers.ts` na wspólnym `src/mocks/db`: przejścia według RB-16,
      RB-26, RB-27, RB-31, `allowedActions`, saldo, kolizje, zamiana auta, wydłużenie z karą, `version` i 409. Dane
      zawierają kolizję (spóźnione BMW zarezerwowane na dziś) i zakończoną rezerwację z zaległością.

## Testy

- [ ] Akcje rezerwacji: widoczność z `allowedActions`, potwierdzenia, obsługa 409 (`CarStillRented`, `Overlap`,
      `ConcurrentModification`).
- [ ] Zamiana auta i wydłużenie: lista aut zastępczych, podgląd ceny, kara wymaga powodu.
- [ ] Formularz protokołu: walidacja przebiegu, etykieta paliwo/bateria, „wymaga serwisu”.
- [ ] Formularz auta: zależny select marka → model, `CanDeactivate`, upload.

## Definition of Done

- Pracownik przechodzi pełny cykl na mocku: potwierdzona → wydanie → opóźniony zwrot → wydłużenie z karą → zwrot →
  „Zakończona” z widocznym saldem; kolizję rozwiązuje zamianą auta. Dashboard i lista floty odzwierciedlają zmiany.

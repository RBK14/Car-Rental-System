# Etap 4: Funkcje z gotowym API (użytkownicy i klienci)

**Zadanie:** CRS-24 (4.1 użytkownicy i role) · gałąź `feature/CRS-24-management-screens`; CRS-22 (4.2 klienci) · gałąź `feature/CRS-22-staff-rentals`

**Cel:** dowieźć ekrany, dla których backend już ma endpointy, i przy okazji **ustalić wzorce** listy z filtrami i
formularza z walidacją z serwera. Etapy 5–9 je kopiują.
**Zależności:** etap 3. **API:** gotowe (`/api/admin/users`, `/api/staff/customers`) i mock rozszerzeń z CRS-113
(`GET /api/admin/users/counts`, `POST /api/admin/users/{id}/unlock`).

## Ekrany

| Ekran                                             | Figma node | Trasa                      | Endpointy                                                                     |
| ------------------------------------------------- | ---------- | -------------------------- | ----------------------------------------------------------------------------- |
| Administrator 02 Użytkownicy i role               | `30:718`   | `/panel/admin/uzytkownicy` | `GET/POST /api/admin/users`, `GET /{id}`, `PUT /{id}/role`, `POST /{id}/lock` |
| Pracownik 08 Lista klientów                       | `29:2272`  | `/panel/klienci`           | `GET /api/staff/customers`                                                    |
| Szczegóły klienta (panel boczny lub osobna trasa) | `29:2272`  | `/panel/klienci/:id`       | `GET /api/staff/customers/{id}`                                               |

## Wzorzec listy (do ponownego użycia)

- **Stan w URL:** `?page=2&pageSize=20&sort=lastName,-email&search=kow&role=Staff`. Komponent strony dostaje query
  params przez `input()`. Zmiana filtra to `router.navigate([], { queryParams, queryParamsHandling: 'merge' })`.
  Zmiana filtra resetuje `page` do 1.
- **Store listy:** `httpResource` sterowany `computed` z parametrów. Daje `value`, `isLoading`, `error` i `reload()`
  bez ręcznego zarządzania subskrypcjami. Poprzednie dane zostają widoczne podczas ładowania (bez migotania tabeli).
- **Wyszukiwanie:** debounce 300 ms, minimalna długość wg walidatora backendu (`Identity.SearchTooLong` → limit długości).
- **Sortowanie:** klucze tylko z białej listy backendu (`lastName`, `firstName`, `email`; `-` oznacza malejąco).
  Nagłówek tabeli ustawia `sort`, a nieznane klucze z URL są ignorowane.
- **Stany:** ładowanie (skeleton), pusto (z „Wyczyść filtry”), błąd (z „Spróbuj ponownie”).
- Abstrakcja wielokrotnego użytku w `shared/util/paging`: `listQueryFromParams()`, `toQueryParams()`, typ
  `ListQuery<TFilters>`.

## Wzorzec formularza z mutacją

- Formularz w dialogu (CDK Dialog), typowany `FormGroup`, przycisk z `loading`.
- Po 400 `Validation.Failed`: `applyServerErrors(form, problem)`. Po 409: komunikat w `app-alert` w dialogu.
- Po sukcesie: zamknięcie dialogu, toast i `reload()` listy (bez ręcznej mutacji cache).
- Akcje nieodwracalne (blokada konta) przez `ConfirmDialog` z opisem skutków.

## Zakres

### 4.1 Użytkownicy i role (`features/admin/users`, CRS-24)

- [ ] Zakładki z makiety zmapowane na filtr `role` w URL, z licznikami z `GET /api/admin/users/counts` (CRS-113).
      Bez kolumny „Ostatnie logowanie” (poza MVP).
- [ ] Tabela: użytkownik (avatar, imię i nazwisko, e-mail), telefon, rola (badge), status (aktywny/zablokowany), akcje.
- [ ] Toolbar: wyszukiwarka + filtry z makiety.
- [ ] „Dodaj pracownika”: dialog `CreateStaffUserRequest` (e-mail, hasło, imię, nazwisko, telefon, rola Staff/Admin).
- [ ] Zmiana roli: dialog z wyborem Staff/Admin. Obsługa `Identity.NotStaffAccount` (klienta nie da się awansować) i
      `Identity.CannotModifyOwnAccount`.
- [ ] Blokada konta: potwierdzenie, a po sukcesie badge „Zablokowane”. Akcja niedostępna dla własnego konta (ukryta
      lub wyłączona z opisem). Odblokowanie: `POST /api/admin/users/{id}/unlock` (CRS-113, mock).
- [ ] Karty ról (Pracownik, Administrator) z listą uprawnień: treść statyczna zgodna z WN-05 i RB-18.

### 4.2 Klienci (`features/staff/customers`, CRS-22)

- [ ] Lista z wyszukiwarką (imię, nazwisko, e-mail, telefon) i sortowaniem. Kolumny liczby rezerwacji i daty ostatniej
      rezerwacji dojdą z CRS-113 (rozszerzenie istniejącego endpointu). Bez edycji danych i statusów klienta (poza MVP).
- [ ] Szczegóły klienta: dane kontaktowe + lista jego rezerwacji (`CustomerReservationSummary`) z linkami do szczegółów
      rezerwacji w panelu (etap 8; do tego czasu link nieaktywny).

## Testy

- [ ] Store listy: mapowanie query params na zapytanie, reset strony przy zmianie filtra.
- [ ] Strona użytkowników: filtr przez zakładki, dodanie pracownika z błędem `EmailTaken`, blokada z potwierdzeniem
      (Testing Library + MSW z handlerami odwzorowującymi prawdziwe API).

## Definition of Done

- Oba ekrany działają na prawdziwym backendzie (seed: konto admina z `admin@carrental.local`).
- Wzorce listy i formularza zastosowane w obu ekranach i gotowe do skopiowania w etapach 5–9.

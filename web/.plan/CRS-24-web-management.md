# CRS-24: Ekrany zarządzania – flota, kategorie, cennik, użytkownicy

**Gałąź:** `feature/CRS-24-web-management` (od `feature/CRS-25-angular-app-skeleton`; po merge'u CRS-25 scalić `main`)
**Źródła:** zadanie „Ekrany zarządzania: flota, kategorie, cennik, użytkownicy” na tablicy Scrum (Notion ma
pierwszeństwo nad planem), strona „Ekrany aplikacji” (pracownik 6–7, administrator 1–3), Figma `02 · Pracownik` i
`03 · Administrator`, etapy 4.1, 8B i 9 planu.
**Zależy od:** CRS-25. Równolegle z CRS-27 i CRS-22.

## Zakres według Notion

- **Flota (pracownik):** lista aut z filtrami i paginacją, formularz dodania i edycji (marka i model, wyposażenie ze
  słowników), zmiana statusu z powodem, upload zdjęcia.
- **Kategorie i cennik (administrator):** lista kategorii z dodawaniem, edycją nazwy i usuwaniem z komunikatem przy 409,
  edycja stawki dobowej z informacją, że zmiana dotyczy tylko nowych rezerwacji (RB-07).
- **Użytkownicy (administrator):** lista z rolami, formularz nowego pracownika, zmiana roli i blokada z potwierdzeniem.
- **Słowniki (administrator):** zadanie ich nie wymienia, ale rejestr decyzji w Notion mówi, że marki, modele i
  wyposażenie zarządza administrator, a Figma ma ekran „02 · Słowniki”. Wchodzą do tego zadania.

## Ekrany

| Ekran (Figma)                       | Węzeł     | Trasa                                                                        |
| ----------------------------------- | --------- | ---------------------------------------------------------------------------- |
| Pracownik 06 Lista samochodów       | `58:2104` | `/panel/samochody`                                                           |
| Pracownik 07 Zarządzanie flotą      | `58:2672` | `/panel/flota` (dodawanie i edycja: `/panel/flota/nowy`, `/panel/flota/:id`) |
| Administrator 01 Kategorie i stawki | `59:908`  | `/panel/admin/kategorie`                                                     |
| Administrator 02 Słowniki           | `59:1303` | `/panel/admin/slowniki`                                                      |
| Administrator 03 Użytkownicy i role | `59:1797` | `/panel/admin/uzytkownicy`                                                   |

Cennik nie ma osobnego ekranu: w Figmie kalkulator ceny jest kartą ekranu kategorii. Trasy pod `/panel` są już w
`staff.routes.ts` i `admin.routes.ts` (placeholdery z CRS-25); to zadanie je podmienia.

## Stan API (24.11.2026)

| Obszar                                                                              | Stan                         | Klient           |
| ----------------------------------------------------------------------------------- | ---------------------------- | ---------------- |
| `/api/staff/cars` (lista, CRUD, `PUT .../status`, zdjęcie, `upcoming-reservations`) | gotowy                       | `@api/generated` |
| `GET /api/staff/cars/summary` (kafelki)                                             | mock (CRS-111)               | `@api/draft`     |
| Status wyliczany auta (Zarezerwowany, Wynajęty, Opóźniony zwrot)                    | rozszerzenie listy (CRS-111) | po regeneracji   |
| `/api/staff/fleet/*` (odczyt), `/api/admin/fleet/*` (zapis i usuwanie)              | gotowy (CRS-109, CRS-119)    | `@api/generated` |
| `/api/admin/categories` (z `{id}`, `rate`, DELETE), `/api/staff/categories`         | gotowy (CRS-97)              | `@api/generated` |
| `GET /api/catalog/price` (kalkulator)                                               | mock (CRS-108)               | `@api/draft`     |
| `/api/admin/users` (lista, tworzenie, rola, blokada)                                | gotowy                       | `@api/generated` |
| `GET /api/admin/users/counts`, `POST .../unlock`                                    | mock (CRS-113)               | `@api/draft`     |

Backend pilnuje współbieżności przez `xmin` bez pola `version`: 409 `*.ConcurrentModification` daje komunikat i
przeładowanie. Kody błędów mają już teksty w `pl.json`.

## Kroki

### 1. Wzorzec listy (tworzy to zadanie, używa CRS-22)

- [x] `shared/util/list/list-query.ts`: `ListQuery<TFilters>` (page, pageSize, sort, filtry) ↔ query params, reset
      strony przy zmianie filtra, odrzucanie nieznanych kluczy sortowania (biała lista z backendu).
- [x] Wzorzec strony listy: `httpResource` sterowany parametrami z `input()` trasy, `app-data-table` z `[(sort)]`,
      `app-pagination`, wyszukiwarka z debounce 300 ms, stany ładowania, pusty i błąd. Pierwszy ekran: użytkownicy.
- [x] Wzorzec formularza w dialogu (CDK Dialog, `app-dialog-header|body|footer`): `applyServerErrors` dla 400,
      `app-alert` dla 409, po sukcesie toast i `reload()` listy.

### 2. Użytkownicy i role (`features/admin`)

- [x] Zakładki (Wszyscy, Pracownicy, Administratorzy, Zablokowani) jako filtr w URL z licznikami z
      `/api/admin/users/counts` (draft).
- [x] Tabela: użytkownik (`app-cell-stack` z awatarem, e-mail), telefon, rola (badge), status, akcje.
- [x] Karta „Nowe konto” (formularz obok tabeli jak w Figmie): imię, nazwisko, e-mail, telefon, rola (Staff/Admin),
      hasło początkowe z podpowiedzią polityki.
- [x] Zmiana roli (`Identity.NotStaffAccount`, `Identity.CannotModifyOwnAccount`), blokada przez `ConfirmDialog`,
      odblokowanie (draft `unlock`). Akcje niedostępne na własnym koncie.
- [x] Karty ról „Pracownik” i „Administrator” z uprawnieniami (treść statyczna zgodna z RB-18 i WN-05).

### 3. Kategorie i stawki (`features/admin`)

- [x] Tabela kategorii (nazwa, stawka dobowa, liczba aut, akcje), sortowanie `name` i `dailyRate`.
- [x] Karta edycji (wybrany wiersz lub nowa kategoria): nazwa (`PUT /{id}`), stawka osobno (`PUT /{id}/rate`) z alertem,
      że zmiana dotyczy tylko nowych rezerwacji (RB-07). Usuwanie przez `ConfirmDialog`; 409 `Catalog.CategoryInUse`
      jako komunikat.
- [x] Karta „Kalkulator”: kategoria + odbiór i zwrot → wiersze stawki, liczby dób i ceny z `/api/catalog/price`
      (draft). Front tylko prezentuje wynik (RB-06). Walidator terminu z `shared/util/dates/rental-period.ts` (CRS-27);
      jeśli CRS-27 nie będzie jeszcze w `main`, wziąć jego plik bez zmian.

### 4. Słowniki (`features/admin`)

- [x] Trzy karty jak w Figmie: marki, modele wybranej marki, wyposażenie. Każda: pole „Dodaj”, lista z liczbą użyć
      (`modelCount`, `carCount`), zmiana nazwy i usuwanie (`ConfirmDialog`).
- [x] Błędy: nazwa zajęta (`Fleet.MakeNameTaken`, `ModelNameTaken`, `EquipmentNameTaken`), 409
      `Fleet.DictionaryItemInUse` przy usuwaniu używanej pozycji (alert z Figmy w karcie modeli).

### 5. Lista samochodów (`features/staff`)

- [x] Kafelki: wszystkie, dostępne, w wynajmie, niedostępne (z liczbą w serwisie) z `/api/staff/cars/summary` (draft).
- [x] Tabela: pojazd (`app-cell-stack` ze zdjęciem SM, rejestracja), kategoria, skrzynia, paliwo, miejsca, przebieg,
      status (`app-car-status`), akcje. Filtry w URL: wyszukiwarka, status, kategoria, marka, skrzynia, paliwo.
      Sortowanie: `registrationNumber`, `make`, `model`, `category`, `seats`, `mileage`.
- [x] Do czasu CRS-111 lista pokazuje statusy zapisane (Dostępny, Niedostępny, Wycofany); wyliczane dojdą po
      regeneracji klienta bez zmian w widoku (`app-car-status` je zna).

### 6. Zarządzanie flotą (`features/staff`)

- [x] Formularz dodania i edycji: rejestracja, marka → model (`linkedSignal` czyści model po zmianie marki), kategoria
      (`/api/staff/categories`), skrzynia, napęd, paliwo, miejsca (1–9), przebieg, wyposażenie (checkboxy ze słownika).
      Bez pól spoza MVP (rok, VIN, stawka per auto). `CanDeactivate` przy niezapisanych zmianach.
- [x] Błędy: `Fleet.DuplicateRegistration`, `Fleet.CarHasReservations` (zmiana kategorii lub skrzyni auta z
      rezerwacjami), `Fleet.ConcurrentModification`.
- [x] Zdjęcie: upload JPEG/PNG/WebP do 5 MB z podglądem (`Fleet.UnsupportedPhotoType`, `Fleet.PhotoTooLarge`).
- [x] Zmiana statusu: Dostępny, Niedostępny (wymagany powód, np. „Service”, RB-11), Wycofany. Przed zmianą ostrzeżenie z
      listą nadchodzących rezerwacji (`upcoming-reservations`); po zmianie trafiają one do konfliktów (CRS-122).

## Testy

- [x] `list-query`: query params ↔ zapytanie, reset strony, nieznane sortowanie.
- [x] Użytkownicy: zakładki, dodanie konta z `EmailTaken`, blokada z potwierdzeniem.
- [x] Kategorie: zmiana stawki (dodatnia, dwa miejsca po przecinku), 409 przy usuwaniu, kalkulator.
- [x] Słowniki: dodanie, duplikat, usuwanie używanej pozycji.
- [x] Formularz auta: marka → model, `CanDeactivate`, upload, powód niedostępności.

## Definition of Done

- Administrator zarządza kontami, kategoriami, stawkami i słownikami; pracownik flotą. Wszystko na prawdziwym backendzie
  poza kafelkami floty, licznikami i odblokowaniem kont oraz kalkulatorem (mock do czasu CRS-111, CRS-113, CRS-108).
- `lint`, `format:check`, `test`, `build` przechodzą; wygenerowany klient aktualny względem `main`.

## Realizacja

- Wzorzec listy: `shared/util/list/list-query.ts` (`injectListQuery`, filtry `textFilter`/`idFilter`/`enumFilter`,
  biała lista sortowania) i `shared/util/http/run-action.ts` (błędy mutacji: pola formularza albo tekst kodu).
- Zakładki użytkowników to role (Wszyscy, Pracownicy, Administratorzy, Klienci): `GET /api/admin/users` filtruje po
  `role`, ale nie po blokadzie, więc „Zablokowani” z Figmy czekają na filtr w backendzie. Status blokady jest w tabeli.
- Mock `/api/admin/users` (domena `users`, w dev domyślnie backend) do testów i pracy bez backendu.
- Trasy floty: `/panel/flota` → `/panel/flota/nowy`, edycja `/panel/flota/:id` (`/panel/samochody/:id` przekierowuje),
  `unsavedChangesGuard` przy niezapisanych zmianach. Powód niedostępności: Serwis, Uszkodzenie, Czyszczenie albo opis.

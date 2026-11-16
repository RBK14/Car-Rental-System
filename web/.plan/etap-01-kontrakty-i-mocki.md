# Etap 1: Kontrakty API i mocki

**Zadanie:** CRS-25 · gałąź `feature/CRS-25-angular-app-skeleton`

**Status:** zrealizowany (16.11.2026), poza przeglądem kontraktu z backendem. Odstępstwa: sekcja „Realizacja”.

**Cel:** jeden sposób dostępu do API, niezależny od tego, czy endpoint już istnieje. To ten etap pozwala budować
wszystkie widoki przed powstaniem backendu.
**Zależności:** etap 0. **Równolegle z:** etap 2. **API:** gotowe Identity + kontrakt roboczy reszty.

## Zasada działania

```
openapi.json (backend, gotowe)  ─┐
                                 ├─ Orval ─► src/app/api/generated  (typy + serwisy Angular HttpClient)
api-draft/openapi.draft.yaml    ─┘          src/app/api/draft      (to samo dla brakujących endpointów)

features/*/data-access ──► serwisy z @api/generated lub @api/draft ──► HttpClient ──► /api/...
                                                                                       │
                                     dev z mocks=true: MSW w przeglądarce ◄────────────┤ (endpointy z draftu)
                                     pozostałe żądania: proxy → backend :5006 ◄────────┘
```

- Kod aplikacji zawsze woła prawdziwe URL-e. Mock działa na poziomie sieci (Service Worker), więc ten sam kod w
  produkcji i w dev.
- Kontrakt roboczy (`openapi.draft.yaml`) to **propozycja dla backendu**. Po uzgodnieniu backend implementuje go 1:1,
  a po merge'u endpoint znika z draftu (procedura w [README](README.md#podpinanie-endpointów-proces-ciągły-nie-osobny-etap)).

## Zakres

### 1.1 Orval (CRS-25)

- [x] `npm i -D orval`, plik `orval.config.ts` z dwoma projektami:
  - `api`: input `../backend/src/CarRental.Api/openapi.json`, output `src/app/api/generated`, `client: 'angular'`,
    `mode: 'tags-split'`.
  - `draft`: input `api-draft/openapi.draft.yaml`, output `src/app/api/draft`, te same opcje.
- [x] Skrypt `npm run api:generate`. Wygenerowany kod commitujemy, żeby CI frontu nie zależało od builda backendu.
- [x] Krok w CI: `api:generate` + `git diff --exit-code src/app/api`. Wykrywa nieaktualnego klienta po zmianie
      `openapi.json`.
- [x] Aliasy: `@api/generated`, `@api/draft`.

### 1.2 Kontrakt roboczy brakujących endpointów

Konwencje zgodne z istniejącym API: prefiksy `/api/auth`, `/api/staff` (Staff + Admin) i `/api/admin` (Admin),
paging `page`, `pageSize` i `sort` z odpowiedzią `{ items, page, pageSize, totalCount }`, błędy ProblemDetails z `code`,
enumy serializowane jako nazwy, optimistic concurrency przez pole `version`.

**Propozycja do uzgodnienia z backendem** (cennik, słowniki i kategorie są już zgodne z zadaniami CRS-97, CRS-108 i
CRS-109 z tablicy; pozostałe endpointy czekają na przegląd):

| Metoda i ścieżka                                                                                                 | Dostęp                  | Opis                                                                                                                                                                  |
| ---------------------------------------------------------------------------------------------------------------- | ----------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `GET /api/catalog/filters`                                                                                       | public                  | kategorie (id, nazwa, stawka), skrzynie, paliwa, napędy, zakres cen                                                                                                   |
| `GET /api/catalog/cars`                                                                                          | public                  | dostępne auta: `startAt`, `endAt`, `categoryId[]`, `transmission`, `fuelType`, `minPrice`, `maxPrice`, paging/sort. Element: auto + `dailyRate`, `days`, `totalPrice` |
| `GET /api/catalog/cars/featured`                                                                                 | public                  | „Popularne” na stronie głównej (lub treść statyczna, pytanie 9)                                                                                                       |
| `GET /api/catalog/cars/{id}`                                                                                     | public                  | szczegóły auta + wyposażenie. Z `startAt` i `endAt`: wycena i `available`                                                                                             |
| `POST /api/reservations`                                                                                         | client                  | `{ carId, startAt, endAt, driver }` → 201 rezerwacja `PendingPayment` (RB-04, RB-14). 409 przy konflikcie terminu                                                     |
| `GET /api/reservations`                                                                                          | client                  | moje rezerwacje: `scope=active\|history`, paging                                                                                                                      |
| `GET /api/reservations/{id}`                                                                                     | client                  | szczegóły własnej rezerwacji + historia statusów + płatność + `allowedActions`                                                                                        |
| `POST /api/reservations/{id}/payment`                                                                            | client                  | symulowana płatność, nagłówek `Idempotency-Key` (RB-20, WN-10). Bez danych karty w body                                                                               |
| `POST /api/reservations/{id}/cancel`                                                                             | client                  | anulowanie (RB-08)                                                                                                                                                    |
| `GET /api/staff/dashboard`                                                                                       | staff                   | liczniki + listy dzisiejszych odbiorów i zwrotów, stan floty, „uwaga” (opóźnione)                                                                                     |
| `GET /api/staff/reservations`                                                                                    | staff                   | lista: `status[]`, `search`, `from`, `to`, paging/sort                                                                                                                |
| `GET /api/staff/reservations/{id}`                                                                               | staff                   | szczegóły + klient + protokoły + historia + `allowedActions`                                                                                                          |
| `PUT /api/staff/reservations/{id}/notes`                                                                         | staff                   | `{ notes, version }` (RB-17)                                                                                                                                          |
| `POST /api/staff/reservations/{id}/issue`                                                                        | staff                   | wydanie `{ mileage, energyLevel, note?, version }` (RB-09)                                                                                                            |
| `POST /api/staff/reservations/{id}/return`                                                                       | staff                   | zwrot `{ mileage, energyLevel, note?, version }` (RB-10)                                                                                                              |
| `POST /api/staff/reservations/{id}/cancel`                                                                       | staff                   | `{ reason?, version }` (RB-22, RB-23)                                                                                                                                 |
| `POST /api/staff/reservations/{id}/no-show`                                                                      | staff                   | `{ version }` (RB-16)                                                                                                                                                 |
| `POST /api/staff/reservations/{id}/late-return`                                                                  | staff                   | `{ version }` (RB-16)                                                                                                                                                 |
| `GET /api/staff/cars`                                                                                            | staff                   | flota: `status[]` (wyliczony), `categoryId`, `search`, paging/sort + liczniki                                                                                         |
| `GET /api/staff/cars/{id}`                                                                                       | staff                   | szczegóły auta + historia statusów                                                                                                                                    |
| `POST /api/staff/cars`, `PUT /api/staff/cars/{id}`                                                               | staff                   | dodanie i edycja auta (`version`)                                                                                                                                     |
| `POST /api/staff/cars/{id}/status`                                                                               | staff                   | `{ status: Unavailable\|Available\|Retired, reason?, version }` (RB-11)                                                                                               |
| `PUT /api/staff/cars/{id}/photo`                                                                                 | staff                   | upload zdjęcia (`multipart/form-data`)                                                                                                                                |
| `GET/POST /api/admin/makes`, `PUT /api/admin/makes/{id}` (tak samo `models?makeId=` i `equipment`)               | admin, odczyt też staff | słowniki floty: zarządza administrator, pracownik czyta je do formularza auta (CRS-109)                                                                               |
| `GET /api/staff/categories`                                                                                      | staff                   | kategorie ze stawkami tylko do odczytu: formularz auta i cennik (CRS-109)                                                                                             |
| `GET /api/catalog/price?categoryId&from&to`                                                                      | public                  | podgląd ceny (RB-06), także kalkulator cennika (CRS-108)                                                                                                              |
| `GET/POST /api/admin/categories`, `PUT/DELETE /api/admin/categories/{id}`, `PUT /api/admin/categories/{id}/rate` | admin                   | kategorie; stawka dobowa zmieniana osobnym endpointem i tylko dla nowych rezerwacji (CRS-97, RB-07)                                                                   |

- [x] Rozpisać powyższe w `web/api-draft/openapi.draft.yaml`: schematy DTO z polami z encji domenowych (`Car`,
      `Reservation`, `HandoverProtocol`, `ReservationHistory`, `Payment`, `Category`) i z makiet.
- [x] Odpowiedzi błędów opisać tak jak w `openapi.json` backendu (ProblemDetails z `code`).
- [ ] Przejrzeć draft z backendem i rozstrzygnąć [otwarte pytania](README.md#otwarte-pytania-do-backendu-i-dokumentacji).
      Draft po przeglądzie to umowa.

### 1.3 MSW

- [x] `npm i -D msw`, `npx msw init public --save`. Plik `mockServiceWorker.js` kopiować **tylko** w konfiguracji
      `development` (osobny wpis `assets` lub katalog `public-dev/`). Nie może trafić do builda produkcyjnego.
- [x] `src/main.ts`: gdy `environment.mocks`, przed `bootstrapApplication` uruchamia `worker.start({ onUnhandledRequest: 'bypass' })`.
      Niezamockowane żądania idą przez proxy do backendu.
- [x] Struktura:
  ```
  src/mocks/
    browser.ts          # setupWorker(...handlers)
    node.ts             # setupServer(...handlers) dla Vitest
    handlers.ts         # rejestr: lista domen z flagą włączenia
    db/                 # stan w pamięci (fixture'y = seed backendu: kategorie, marki, modele, wyposażenie, ~15 aut)
    rules/              # symulacja reguł: dostępność (RB-01, RB-03, RB-04), cena (RB-06), przejścia statusów
    handlers/<domena>.handlers.ts
  ```
- [x] Handlery zwracają **typy z `@api/draft`**, więc zmiana kontraktu psuje kompilację mocka, a nie działanie w
      runtime.
- [x] Symulacja: opóźnienie 200–600 ms, sesja zalogowanego użytkownika z rolą przełączaną parametrem
      (`localStorage['mock-role']`), aby dało się testować panele bez backendu.
- [x] Scenariusze błędów wymuszane z dev-toolbara albo `localStorage` (np. konflikt terminu 409, 500).
- [ ] Mała nakładka dev (tylko z `mocks=true`), która pokazuje włączone mocki i przełącza rolę.

### 1.4 Wzorzec data-access (do kopiowania w feature'ach)

```ts
// features/staff/data-access/reservations-api.ts – cienka fasada nad wygenerowanym serwisem + mapper
// features/staff/data-access/reservations-store.ts – stan (signals), wywołuje fasadę
// features/staff/data-access/reservation-mapper.ts – DTO → model frontu (daty → Date, enumy → typy domenowe)
```

- [x] Wspólne typy: `Page<T>`, `PageRequest`, `SortState` w `shared/util/paging`.
- [ ] Helper `toHttpParams(query)` dla filtrów z query params.

## Testy

- [x] Vitest: `setupFiles` uruchamia `server.listen()`, `resetHandlers()` i `close()` z `src/mocks/node.ts`. Testy stron
      i komponentów korzystają z tych samych handlerów.
- [x] Testy reguł mocka (cena, dostępność), aby mock nie wprowadzał w błąd.

## Definition of Done

- `npm run api:generate` generuje klienta z obu źródeł, lint i build przechodzą.
- W dev z `mocks=true` przykładowe `GET /api/catalog/cars` zwraca dane z mocka, a `GET /api/auth/me` trafia do
  prawdziwego backendu.
- Kontrakt roboczy przejrzany z backendem, otwarte pytania rozstrzygnięte albo opisane jako założenia.

## Realizacja: zmiany względem pierwotnego planu

- **Liczby w kontrakcie backendu:** .NET opisuje każdą liczbę jako `integer | string` (bo przy odczycie JSON akceptuje
  też liczby w stringach), więc Orval generował typy `number | string`. `orval.config.ts` ma transformację, która
  zostawia `number`. Lepiej poprawić to w backendzie (`JsonNumberHandling.Strict` albo transformer OpenAPI) – wtedy
  transformacja przestanie być potrzebna.
- **Nagłówki jako argumenty:** `headers: true` w Orvalu, żeby `Idempotency-Key` był parametrem metody płatności.
- **MSW 3:** opcja nazywa się `onUnhandledFrame` (w v2: `onUnhandledRequest`). Skrypt workera leży w `public-dev/`, a
  `angular.json` kopiuje go tylko w konfiguracji `development`. `src/start-mocks.ts` (no-op) jest w developmencie
  podmieniany na `start-mocks.development.ts`, więc MSW i dane mocków nie trafiają do builda produkcyjnego
  (sprawdzone w `dist/`).
- **Zamiast nakładki dev – ustawienia w `localStorage`** (szczegóły w `src/mocks/http/mock-http.ts`), żeby nie
  dokładać komponentu UI przed Design Systemem:
  - `mocks:domains` – nadpisanie mockowanych domen, np. `{"auth": true}` pozwala pracować całkowicie bez backendu
    (wszyscy użytkownicy mocka mają hasło `Haslo123!`, np. `admin@carrental.local`, `pracownik@carrental.local`,
    `jan.kowalski@example.com`),
  - `mocks:user-id` – w imieniu kogo działają mocki, gdy sesję trzyma prawdziwy backend (domyślnie klient 1001),
  - `mocks:force-errors` – wymuszenie błędu, np. `{"POST /api/reservations": 409}`,
  - `mocks:latency` – opóźnienie w ms (domyślnie 300, w testach 0).
- **Rejestr domen:** `src/mocks/handlers.ts` (`mockedByDefault`). Po dostarczeniu domeny przez backend ustawia się
  `false` albo usuwa domenę razem z handlerami.
- **Dane mocków** odwzorowują seed backendu (kategorie, marki, modele, wyposażenie, 16 aut) i dodają użytkowników oraz
  rezerwacje we wszystkich statusach z datami względem „teraz”, więc dashboard zawsze ma dzisiejsze odbiory i zwroty.
- **`toHttpParams` pominięty:** wygenerowane serwisy przyjmują parametry jako obiekt. Na razie wspólne są tylko typy
  `PageResult`, `PageRequest` i `pageCount` (`shared/util/paging`); helpery listy z query params powstaną przy
  pierwszym ekranie listy (etap 4).
- **Testy:** `src/testing/msw-setup.ts` (`setupFiles` w `angular.json`) uruchamia serwer MSW dla każdego pliku testów
  i resetuje dane po każdym teście. `src/mocks/mocks.spec.ts` sprawdza reguły mocków przez te same wygenerowane klienty,
  których używa aplikacja.

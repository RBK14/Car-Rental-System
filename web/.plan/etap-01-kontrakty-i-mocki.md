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
enumy serializowane jako nazwy, optimistic concurrency przez pole `version` (backend ostatecznie używa `xmin` bez pola w API, patrz README).

**Kontrakt roboczy** (`web/api-draft/openapi.draft.yaml`) odwzorowuje zadania backendowe z tablicy w Notion
(CRS-11, CRS-97, CRS-103–CRS-114), reguły RB-01–RB-31 i „Architektura i decyzje techniczne”:

| Obszar                | Endpointy                                                                                                                                                                                                                              | Zadania           |
| --------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ----------------- |
| Konto                 | `PUT /api/auth/me`, `GET /api/admin/users/counts`, `POST /api/admin/users/{id}/unlock`                                                                                                                                                 | CRS-113           |
| Katalog               | `GET /api/catalog/filters`, `/featured`, `/cars?from&to&…`, `/cars/{id}?from&to`, `/price?categoryId&from&to`                                                                                                                          | CRS-104, CRS-108  |
| Rezerwacje klienta    | `POST /api/reservations`, `GET /api/reservations/mine` (+ `/counts`), `GET /{id}`, `POST /{id}/pay`, `POST /{id}/cancel`                                                                                                               | CRS-11, 105, 112  |
| Pracownik: rezerwacje | `GET /api/staff/reservations` (+ `/counts`, `/{id}`), `PATCH /{id}/notes`, `POST /{id}/` + `cancel`, `issue`, `return`, `mark-late`, `mark-no-show`, `replace-car`, `extend`; `GET /{id}/replacement-cars`, `GET /api/staff/conflicts` | CRS-106, 107, 110 |
| Pracownik: dashboard  | `GET /api/staff/dashboard`, `GET /api/staff/search?q`                                                                                                                                                                                  | CRS-110, CRS-114  |
| Flota                 | `GET/POST /api/staff/cars`, `GET /summary`, `GET/PUT /{id}`, `POST /{id}/status`, `GET /{id}/upcoming-reservations`, `POST /{id}/photo`                                                                                                | CRS-103, 110, 111 |
| Słowniki i kategorie  | `/api/admin/fleet/makes                                                                                                                                                                                                                | models            | equipment`, odczyt `/api/staff/fleet/*`, `GET /api/staff/categories`, `/api/admin/categories`(+`PUT /{id}/rate`) | CRS-97, CRS-109 |

Szczegóły, których zadania nie określają, są w opisach endpointów oznaczone „Assumption” (pytanie 14 w README).

- [x] Rozpisać powyższe w `web/api-draft/openapi.draft.yaml`: schematy DTO z polami z encji domenowych (`Car`,
      `Reservation`, `HandoverProtocol`, `ReservationHistory`, `Payment`, `Category`) i z makiet.
- [x] Odpowiedzi błędów opisać tak jak w `openapi.json` backendu (ProblemDetails z `code`).
- [x] Wyrównać draft z zadaniami backendowymi z tablicy i rozstrzygnąć [otwarte pytania](README.md#otwarte-pytania-do-backendu-i-dokumentacji).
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

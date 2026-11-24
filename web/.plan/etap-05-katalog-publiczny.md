# Etap 5: Katalog publiczny

**Zadanie:** CRS-27 · gałąź `feature/CRS-27-public-search-account`

**Cel:** strona główna, wyszukiwarka dostępnych aut z filtrami i szczegóły auta. To ścieżka wejścia do rezerwacji.
**Zależności:** etap 3 (layout publiczny). **API:** mock (`/api/catalog/filters`, `/featured`, `/cars`, `/cars/{id}`, `/price`; CRS-104, CRS-108).

## Ekrany

| Ekran                                 | Figma node | Trasa            |
| ------------------------------------- | ---------- | ---------------- |
| Klient 01 Strona główna               | `23:276`   | `/`              |
| Klient 02 Lista dostępnych samochodów | `23:587`   | `/samochody`     |
| Klient 03 Szczegóły samochodu         | `23:896`   | `/samochody/:id` |

## Zakres

### 5.1 Model wyszukiwania (`features/public/data-access`)

- [ ] `SearchCriteria` (termin `from`/`to`, kategorie, marki, skrzynia, napęd, paliwo, miejsca, cena maksymalna, sort,
      page) serializowane do query params:
      `/samochody?od=2026-12-01T10:00&do=2026-12-04T10:00&kategoria=2&skrzynia=Automatic&cenaMax=300&sort=price`.
      Link da się udostępnić, a przycisk wstecz działa.
- [ ] Walidator terminu: zwrot po odbiorze (RB-02), odbiór nie w przeszłości. Błąd pokazany przy polach search bara.
- [ ] Strefa czasowa: użytkownik wybiera czas lokalny (Europe/Warsaw), do API wysyłamy ISO z offsetem.
- [ ] `CatalogStore`: `filters` (słowniki z `/api/catalog/filters`), `results` (`httpResource` z kryteriów), `quote`.

### 5.2 Strona główna

- [ ] Hero z `app-search-bar`. Submit przechodzi do `/samochody` z kryteriami.
- [ ] Sekcja „Popularne” (3 × `app-car-card`) i „Jak to działa” (3 × `app-feature-item`). Źródło danych według decyzji
      (pytanie 9). Polecane auta z `GET /api/catalog/featured`, opisy sekcji statyczne w `pl.json`.
- [ ] Sekcje poniżej pierwszego ekranu ładowane przez `@defer (on viewport)`.

### 5.3 Lista dostępnych aut

- [ ] Search bar wypełniony z URL. Bez terminu: komunikat zachęcający do wyboru dat (lista bez wyceny) albo wymuszenie
      terminu (do decyzji przy kontrakcie).
- [ ] `app-filters-panel` z opcjami z `GET /api/catalog/filters`: kategorie i marki (checkboxy), skrzynia, paliwo,
      napęd, liczba miejsc, cena maksymalna
      (`app-range-slider`). Zmiana filtra aktualizuje URL z debounce.
- [ ] Toolbar: liczba wyników + termin (chip) + sortowanie (cena rosnąco/malejąco, nazwa).
- [ ] Siatka `app-car-card` z ceną za dobę i za cały wynajem (wartości z API, RB-06) i paginacją.
- [ ] Stan pusty „Brak dostępnych samochodów w tym terminie” (przypadek użycia A2) z propozycją zmiany filtrów.
- [ ] Karta „Informacje o cenach” (`app-alert`) wyjaśniająca doby 24-godzinne.

### 5.4 Szczegóły auta

- [ ] Trasa z `:id` i kryteriami w query params (termin przenosi się z listy).
- [ ] Galeria (`app-car-photo` LG), badge kategorii i dostępności, nazwa (marka + model), wariant.
- [ ] `app-spec-tile` × 6 (miejsca, skrzynia, napęd, paliwo i dwa z wyposażenia) i karta wyposażenia
      (`app-check-item`). Bagażnik, rok i inne dane spoza modelu są poza MVP; klimatyzacja jest pozycją wyposażenia.
- [ ] Karta „Warunki” (treść statyczna: jedna lokalizacja RB-12, brak dodatków RB-13, gwarancja kategorii i skrzyni
      „lub podobny” RB-28). Bez kaucji, limitu km i minimalnego wieku (poza MVP).
- [ ] `app-booking-summary`: termin, stawka, liczba dób, suma (z API). Przycisk „Zarezerwuj” prowadzi do
      `/rezerwacja/dane?auto=:id&od=&do=`, a niezalogowanego przez `authGuard` na logowanie z `returnUrl`.
- [ ] Auto niedostępne w terminie: przycisk wyłączony + komunikat i link do listy z tym samym terminem.
- [ ] Resolver lub `httpResource` z 404, który prowadzi do strony „Nie znaleziono samochodu”.

### 5.5 Mock

- [ ] Handlery `catalog.handlers.ts` na danych z `src/mocks/db` (auta i kategorie jak seed backendu). Dostępność liczona
      z rezerwacji w mocku (RB-01, RB-03), cena z RB-06 (`ceil(godziny / 24)`, minimum 1).

## Testy

- [ ] Serializacja i deserializacja `SearchCriteria` ↔ query params (w tym niepoprawne wartości z URL).
- [ ] Walidator terminu.
- [ ] Lista: zmiana filtra zmienia URL i wyniki, stan pusty (Testing Library + MSW).

## Definition of Done

- Użytkownik przechodzi: strona główna → wybór terminu → lista z filtrami → szczegóły → „Zarezerwuj” (do etapu 6).
- Wszystko działa na mocku, a podpięcie API wymaga tylko procedury z README.

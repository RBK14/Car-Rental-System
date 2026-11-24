# Etap 9: Kategorie, cennik i słowniki

**Zadanie:** CRS-24 · gałąź `feature/CRS-24-management-screens`

**Cel:** konfiguracja klas pojazdów i ich stawek (Administrator, RB-18), podgląd cen (Pracownik) i słowniki floty.
Wszystkie ekrany operują na stawce dobowej kategorii, która jest podstawą ceny (RB-06), albo na danych formularza
auta, dlatego są w jednym etapie.
**Zależności:** etap 4. **API:** mock według CRS-97, CRS-108, CRS-109: `/api/admin/categories` (z
`PUT .../{id}/rate`), `/api/staff/categories`, `/api/catalog/price`, `/api/admin/fleet/makes|models|equipment` (odczyt: `/api/staff/fleet/*`).

## Ekrany

| Ekran                                 | Figma node | Trasa                    | Rola                                  |
| ------------------------------------- | ---------- | ------------------------ | ------------------------------------- |
| Administrator 01 Kategorie samochodów | `30:276`   | `/panel/admin/kategorie` | Admin                                 |
| Pracownik 09 Cennik                   | `29:2791`  | `/panel/cennik`          | Staff (odczyt), Admin (edycja stawek) |
| Słowniki (brak w Figmie)              | –          | `/panel/admin/slowniki`  | Admin                                 |

## Zakres

### 9.1 Kategorie (`features/admin/categories`)

- [ ] Tabela kategorii (nazwa, stawka dobowa, liczba aut, akcje) z wyszukiwarką. Wzorzec listy z etapu 4.
- [ ] Karta „Nowa kategoria” obok tabeli (zgodnie z makietą): nazwa i stawka dobowa. Edycja wybranego wiersza zmienia
      nazwę (`PUT /api/admin/categories/{id}`).
- [ ] Zmiana stawki osobną akcją `PUT /api/admin/categories/{id}/rate` (CRS-97), z informacją, że nie wpływa na
      istniejące rezerwacje (RB-07).
- [ ] Usuwanie: `ConfirmDialog`; 409 `Catalog.CategoryHasCars`, gdy kategoria ma auta.
- [ ] Poza MVP (rejestr decyzji): opis, kaucja i widoczność kategorii (Aktywna/Ukryta) z makiety – nie implementujemy.

### 9.2 Cennik (`features/staff/pricing`)

Stawki zmienia administrator (RB-18); pracownik ma do nich odczyt.

- [ ] Alert z zasadą naliczania (stawka × liczba rozpoczętych dób 24-godzinnych, RB-06).
- [ ] Tabela stawek per kategoria z `GET /api/staff/categories`. Administrator widzi przy stawce akcję zmiany
      (`PUT /api/admin/categories/{id}/rate`); pracownik jej nie ma.
- [ ] Kalkulator: kategoria + termin → liczba dób i cena z `GET /api/catalog/price` (CRS-108). Front tylko prezentuje,
      żeby nie powielać RB-06.
- [ ] Poza MVP: karta „Historia” zmian stawek (brak tabeli w modelu) – nie implementujemy.

### 9.3 Słowniki floty (`features/admin/dictionaries`)

- [ ] Marki, modele (w ramach marki) i wyposażenie: lista, dodanie, zmiana nazwy (CRS-109). Unikalne nazwy, 409
      `Fleet.DuplicateName`. Ekranu nie ma w Figmie: prosty widok z zakładkami na komponentach Design Systemu.

### 9.4 Mock

- [x] Kategorie, stawki (nowa stawka działa tylko dla nowych wycen), lista dla pracownika, podgląd ceny i słowniki na
      `src/mocks/db`.

## Testy

- [ ] Kategorie: tworzenie, zmiana nazwy, zmiana stawki (dodatnia, 2 miejsca po przecinku), 409 przy usuwaniu.
- [ ] Kalkulator: prezentacja wyniku z API, walidacja terminu (współdzielony walidator RB-02 z `shared/util`).
- [ ] Słowniki: dodanie i zmiana nazwy, 409 przy duplikacie.

## Definition of Done

- Admin zarządza kategoriami, stawkami i słownikami, a zmiana stawki jest widoczna w cenniku i w nowych cenach w
  katalogu (na mocku).

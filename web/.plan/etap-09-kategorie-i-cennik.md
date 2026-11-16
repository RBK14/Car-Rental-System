# Etap 9: Kategorie i cennik

**Zadanie:** CRS-24 · gałąź `feature/CRS-24-management-screens`

**Cel:** konfiguracja klas pojazdów (Administrator) i podgląd cen (Pracownik). Oba ekrany operują na stawce dobowej
kategorii (`Category.DailyRate`), która jest podstawą ceny (RB-06), dlatego są w jednym etapie.
**Zależności:** etap 4. **API:** mock (`/api/admin/categories`, `/api/admin/categories/{id}/rate`,
`/api/staff/categories`, `/api/catalog/price`).

## Ekrany

| Ekran                                 | Figma node | Trasa                    | Rola                                  |
| ------------------------------------- | ---------- | ------------------------ | ------------------------------------- |
| Administrator 01 Kategorie samochodów | `30:276`   | `/panel/admin/kategorie` | Admin                                 |
| Pracownik 09 Cennik                   | `29:2791`  | `/panel/cennik`          | Staff (odczyt), Admin (edycja stawek) |

## Zakres

### 9.1 Kategorie (`features/admin/categories`)

- [ ] Tabela kategorii (nazwa, liczba aut, stawka bazowa, kaucja, status, akcje) z wyszukiwarką i filtrem. Wzorzec
      listy z etapu 4.
- [ ] Karta „Nowa kategoria” obok tabeli (nie dialog, zgodnie z makietą): nazwa, opis (textarea), stawka bazowa,
      kaucja, przełącznik „aktywna”. Ten sam komponent w trybie edycji po wybraniu wiersza.
- [ ] Usuwanie: `ConfirmDialog`. 409, gdy kategoria ma auta lub rezerwacje (komunikat z backendu).
- [ ] **Zależne od pytania 2:** opis, kaucja i „aktywna” nie istnieją w modelu. Do decyzji: rozszerzenie backendu albo
      uproszczenie formularza do nazwy i stawki. Komponent piszemy tak, aby pola dało się łatwo ukryć.
- [ ] Stawka zmieniana osobnym endpointem `PUT /api/admin/categories/{id}/rate` (CRS-97), z informacją, że nie
      wpływa na istniejące rezerwacje (RB-07). Edycja kategorii (`PUT /api/admin/categories/{id}`) zmienia tylko nazwę
      i pola opisowe.

### 9.2 Cennik (`features/staff/pricing`)

API według tablicy: stawki należą do administratora (`/api/admin`), a pracownik ma do nich odczyt.

- [ ] Alert z zasadą naliczania (stawka × liczba rozpoczętych dób 24-godzinnych, RB-06).
- [ ] Tabela stawek per kategoria z `GET /api/staff/categories` (odczyt dla pracownika). Administrator widzi przy
      stawce akcję zmiany (`PUT /api/admin/categories/{id}/rate`); pracownik jej nie ma (403 z `/api/admin`).
- [ ] Kalkulator: kategoria + termin → liczba dób i cena z `GET /api/catalog/price` (CRS-108). Front tylko prezentuje,
      żeby nie powielać RB-06.
- [ ] Karta „Historia” zmian cen: **zależna od pytania 3**. Do decyzji ukryta za flagą lub pominięta.

### 9.3 Mock

- [ ] CRUD kategorii na `src/mocks/db` (zmiana stawki wpływa na nowe wyceny w katalogu, nie na istniejące
      rezerwacje), cennik jako widok na kategorie.

## Testy

- [ ] Formularz kategorii: tworzenie, edycja, walidacja kwot (dodatnie, 2 miejsca po przecinku), 409 przy usuwaniu.
- [ ] Kalkulator: prezentacja wyniku z API, walidacja terminu (współdzielony walidator RB-02 z `shared/util`).

## Definition of Done

- Admin zarządza kategoriami, a zmiana stawki jest widoczna w cenniku i w nowych wycenach katalogu (na mocku).

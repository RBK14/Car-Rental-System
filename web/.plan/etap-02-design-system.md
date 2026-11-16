# Etap 2: Design System (shared UI)

**Zadanie:** CRS-25 · gałąź `feature/CRS-25-angular-app-skeleton`

**Cel:** biblioteka komponentów prezentacyjnych odwzorowująca stronę `00 · Design System` z Figmy. Ekrany w kolejnych
etapach składamy wyłącznie z tych komponentów.
**Zależności:** etap 0. **Równolegle z:** etap 1. **API:** nie dotyczy.

## Zasady

- Komponenty nie mają tekstów na sztywno: etykiety, `aria-label` i komunikaty domyślne (np. „Strona X z Y”, „Zamknij”)
  pochodzą z `pl.json` (`common.*`, `ui.<komponent>.*`) albo z inputów.

- Komponenty w `shared/ui/` są **czysto prezentacyjne**: tylko `input()`, `output()` i `model()`, bez wstrzykiwania
  serwisów domenowych i bez wiedzy o API.
- Kontrolki formularzy implementują `ControlValueAccessor` (albo są stylowanym natywnym elementem z dyrektywą), żeby
  działały z Reactive Forms.
- Dostępność wbudowana w komponent: `label` powiązany z polem, `aria-describedby` dla błędów i podpowiedzi,
  `aria-invalid`, widoczny focus, obsługa klawiaturą (Angular CDK `a11y`: `FocusTrap`, `FocusMonitor`,
  `LiveAnnouncer`).
- Style: tokeny jako CSS custom properties, BEM-owe klasy w komponentach, bez `::ng-deep`. Budżet `anyComponentStyle`
  (4 kB ostrzeżenie, 8 kB błąd) pilnuje rozmiaru.
- Zależność: `@angular/cdk` (overlay, a11y, table, stepper jako baza). Bez Angular Material.
- Wymiary i stany komponentów pobieramy z Figmy (`get_design_context` / inspekcja), nie „na oko”.

## Zakres

### 2.1 Tokeny i style globalne (`src/styles/`)

- [ ] Wyciągnąć zmienne z Figmy (kolory, typografia, spacing, radius, cienie) do `_tokens.scss` jako CSS custom properties
      (`--color-brand-500`, `--space-4`, `--radius-md`, …).
- [ ] `_reset.scss`, `_typography.scss` (font z makiety ładowany lokalnie lub z Google Fonts z `font-display: swap`),
      `_utilities.scss` (tylko kilka: `visually-hidden`, `container`, `stack`).
- [ ] Style focusa (`:focus-visible`) i `prefers-reduced-motion`.

### 2.2 Ikony (sekcja „Ikony”, node `30:1210`)

- [ ] Wyeksportować 53 ikony z Figmy jako SVG do jednego sprite'a (`public/icons.svg`).
- [ ] `app-icon` (`name`, `size`, `label?`): bez `label` z `aria-hidden="true"`, z `label` z `role="img"`. Typ `IconName`
      jako unia nazw, żeby literówki były błędem kompilacji.

### 2.3 Podstawowe (node `30:1211`)

- [ ] `button[appButton]` / `a[appButton]`: dyrektywa na natywnym elemencie. Warianty Primary, Secondary, Ghost, Dark,
      Danger, Inverse, rozmiary SM, MD, LG, stan `loading` (blokuje i pokazuje spinner, `aria-busy`).
- [ ] `app-icon-button` (Outline, Ghost, Inverse; wymagany `ariaLabel`).
- [ ] `app-badge` (Success, Warning, Danger, Info, Neutral, Brand, Violet).
- [ ] `app-avatar` (SM, MD, LG, inicjały).
- [ ] `app-checkbox`, `app-toggle` (CVA, `role="switch"`).
- [ ] `app-tabs` + `app-tab`: wzorzec ARIA tabs, strzałki. Wariant „linkowy” dla zakładek sterowanych query params.
- [ ] `app-spec-item`, `app-check-item`, `app-logo`.

### 2.4 Formularze (node `30:1212`)

- [ ] `app-form-field` (etykieta, podpowiedź, błąd, stany Default, Focus, Error, Disabled) z projekcją `input[appInput]`,
      `select[appInput]` i `textarea[appInput]`. Komunikaty błędów bierze z `ErrorMessages` (kody błędów → `errors.*` w `pl.json`).
- [ ] `app-range-slider` (zakres cen, dwa uchwyty), `app-level-slider` (paliwo/bateria 0–100% przy wydaniu i zwrocie).
- [ ] `app-search-field`, `app-search-bar` (termin odbioru i zwrotu, przycisk szukaj) jako komponent prezentacyjny.
      Walidację RB-02 (zwrot po odbiorze) robi walidator formularza, nie komponent.
- [ ] `app-filters-panel`: kontener z sekcjami. Treść filtrów projektuje feature.
- [ ] Data i godzina: natywne `input type="date"` / `type="time"` (albo `datetime-local`) ostylowane zgodnie z makietą.
      Dostępne i działające w Chrome, Edge, Firefox i Safari (WN-02) bez zewnętrznego datepickera.

### 2.5 Nawigacja (node `30:1213`)

- [ ] `app-navbar` (warianty Guest i User; treść linków i menu użytkownika przez inputy i projekcję).
- [ ] `app-nav-link`, `app-footer`, `app-sidebar` + `app-side-nav-item`, `app-topbar`.
- [ ] `app-page-header` (breadcrumb, tytuł, podtytuł, slot akcji), `app-section-header`.
- [ ] `app-stepper` + `app-step` (Done, Current, Upcoming; `aria-current="step"`).
- [ ] `app-pagination`: `page`, `pageSize`, `totalCount` → `pageChange`. Etykiety „Strona X z Y”.
- [ ] `app-dialog` na CDK Dialog z `app-dialog-header` i `app-dialog-footer`. Serwis `ConfirmDialog.open({...}): Promise<boolean>`.

### 2.6 Karty i treść (node `30:1214`)

- [ ] `app-car-card`, `app-reservation-card`, `app-booking-summary` (wiersze przez `app-summary-row` Default/Total),
      `app-feature-item`, `app-spec-tile`, `app-metric-card`, `app-key-value`, `app-timeline` + `app-timeline-item`
      (Done, Current, Upcoming), `app-alert` (Info, Success, Warning, Danger; `role="status"` lub `alert`),
      `app-car-photo` (LG, SM; `NgOptimizedImage`, placeholder).
- [ ] `app-data-table` na CDK Table z typami komórek z makiety (Header, Text, Strong, Badge, User, Vehicle, Actions)
      jako szablony `ng-template`. Sortowanie nagłówków (`aria-sort`), stan pusty i ładowania.
- [ ] Stany wspólne: `app-empty-state`, `app-skeleton`, `app-error-state` (z „Spróbuj ponownie”), `app-spinner`.
- [ ] Toasty: `ToastService` + `app-toast-outlet` (CDK Overlay, `LiveAnnouncer`).

### 2.7 Mapowanie statusów

- [ ] `shared/ui/status/` z mapami `ReservationStatus → tone` i `CarStatus → tone` oraz komponentami
      `app-reservation-status` i `app-car-status`. Etykiety w `pl.json` pod `enums.ReservationStatus.*` i
      `enums.CarStatus.*`, zgodnie z dokumentacją („Oczekuje na płatność”, „Potwierdzona”, „Samochód wydany”,
      „Opóźniony zwrot”, „Zakończona”, „Anulowana”, „Nieodebrana”; „Dostępny”, „Zarezerwowany”, „Wynajęty”,
      „Niedostępny”, „Wycofany”).

### 2.8 Podgląd komponentów

- [ ] Trasa `/_ds` (tylko dev, lazy, wyłączona w produkcji) ze wszystkimi wariantami komponentów. Służy do porównania z
      Figmą i ręcznych testów a11y. Bez Storybooka, żeby nie dokładać narzędzi.

## Testy

- [ ] Testy kluczowych kontrolek: CVA (wartość, disabled, touched), klawiatura w tabs, dialog (focus trap, Esc),
      pagination.
- [ ] Brak błędów `templateAccessibility` w ESLint.

## Definition of Done

- Każdy komponent z listy ma warianty z Figmy, działa z klawiatury i jest widoczny na `/_ds`.
- Porównanie z Figmą (zrzuty) dla Button, Form Field, Car Card, Booking Summary, Data Table i Stepper.

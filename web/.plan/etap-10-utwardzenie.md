# Etap 10: Utwardzenie i wdrożenie

**Zadanie:** nowe zadanie do założenia (np. „Testy e2e, dostępność i wdrożenie frontu”) · gałąź `feature/CRS-<id>-frontend-hardening`

**Cel:** aplikacja kompletna na prawdziwym API, przetestowana i gotowa do wdrożenia oraz demo (spotkanie 4: 30.11.2026,
prezentacja: 14.12.2026).
**Zależności:** etapy 5–9 i podpięcie wszystkich endpointów (procedura w [README](README.md)). **API:** prawdziwe.

## Zakres

### 10.1 Domknięcie podpięcia API

- [ ] Kontrakt roboczy (`api-draft/openapi.draft.yaml`) pusty, wszystkie importy z `@api/generated`.
- [ ] Handlery MSW zostają wyłącznie w testach. W dev `mocks=false` domyślnie.
- [ ] Tabela statusu w README w całości „tak”.

### 10.2 Testy e2e (Playwright)

- [ ] `npm i -D @playwright/test`, konfiguracja w `web/e2e/`, uruchamianie na lokalnym backendzie (Aspire) z danymi
      z seeda.
- [ ] Scenariusze oparte na przypadkach użycia z dokumentacji:
  1. Gość wyszukuje auto, rejestruje się, rezerwuje, płaci → „Potwierdzona”.
  2. Klient anuluje rezerwację przed wydaniem.
  3. Konflikt terminu: dwie rezerwacje tego samego auta (druga dostaje komunikat).
  4. Pracownik: wydanie → zwrot → „Zakończona”. Opóźniony zwrot i nieodebrana.
  5. Pracownik: dodanie auta i oznaczenie jako niedostępne (serwis), auto znika z wyszukiwania.
  6. Admin: dodanie pracownika, zmiana roli, blokada. Kategorie.
  7. Autoryzacja: klient nie wejdzie do `/panel`, pracownik nie wejdzie do `/panel/admin`.
- [ ] Opcjonalnie job e2e w CI (wymaga PostgreSQL w CI) albo uruchamianie lokalne przed demo.

### 10.3 Dostępność (WN-08)

- [ ] Przejście całej aplikacji klawiaturą (kolejność focusa, pułapki w dialogach, skip link).
- [ ] Automatyczny audyt `@axe-core/playwright` w scenariuszach e2e.
- [ ] Kontrast tokenów kolorów (AA), etykiety pól, komunikaty błędów powiązane z polami, `lang="pl"` w `index.html`.

### 10.4 Przeglądarki i UX (WN-01, WN-02)

- [ ] Test ręczny w Chrome, Edge, Firefox i Safari (Playwright: projekty chromium, firefox i webkit).
- [ ] Szlify z harmonogramu: obsługa na komputerach (szerokości 1280–1920), stany ładowania, puste i błędów na każdym
      ekranie, spójne komunikaty.

### 10.5 Wydajność (WN-03)

- [ ] Budżety w `angular.json` (initial ≤ 500 kB ostrzeżenie) przechodzą. Analiza `ng build --stats-json`.
- [ ] Lazy loading każdego feature'a, `@defer` dla ciężkich sekcji, `NgOptimizedImage` dla zdjęć aut (rozmiary,
      `priority` dla hero).
- [ ] Brak zbędnych zapytań (dashboard, listy przy nawigacji wstecz).

### 10.6 Build produkcyjny i wdrożenie

- [ ] `mockServiceWorker.js` i trasa `/_ds` nieobecne w buildzie produkcyjnym (sprawdzić `dist/`).
- [ ] Serwowanie SPA za Caddy (backend ma już `ForwardedHeaders` pod Caddy): fallback tras na `index.html`, `/api`
      proxy do API, nagłówki cache (`index.html` bez cache, assety z hashem długo), nagłówki bezpieczeństwa (CSP
      zgodna z fontami i obrazami, `X-Content-Type-Options`, `Referrer-Policy`).
- [ ] HTTPS wymagany przez cookie `Secure` (WN-04).
- [ ] Krok w CI budujący artefakt produkcyjny (jest już `npm run build`).

### 10.7 Dokumentacja

- [ ] `web/README.md`: uruchomienie, tryb mocków, generowanie API, testy (zamiast domyślnego README z CLI).
- [ ] Wkład do dokumentacji końcowej: instrukcja użytkownika (ścieżki klienta, pracownika i admina ze zrzutami
      ekranów) i scenariusz demo na żywo.

## Definition of Done

- Wszystkie scenariusze e2e przechodzą na prawdziwym backendzie w trzech silnikach przeglądarek.
- Lint, testy, format i build w CI na zielono, brak błędów a11y z axe na kluczowych ekranach.
- Aplikacja wdrożona i dostępna przez HTTPS.

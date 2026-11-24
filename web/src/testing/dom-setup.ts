import { registerLocaleData } from '@angular/common';
import localePl from '@angular/common/locales/pl';
// DOM matchers of Testing Library (toBeChecked, toHaveAttribute, ...) for every test.
import '@testing-library/jest-dom/vitest';

// The application formats dates and amounts in Polish (LOCALE_ID 'pl'), so tests do too.
registerLocaleData(localePl);

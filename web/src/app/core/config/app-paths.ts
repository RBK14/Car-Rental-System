/** Paths of routes that code outside their feature navigates to (e.g. redirects from interceptors and guards). */
export const AppPaths = {
  home: '/',
  cars: '/samochody',
  book: '/zarezerwuj',
  terms: '/regulamin',
  login: '/logowanie',
  register: '/rejestracja',
  account: '/konto',
  myReservations: '/konto/rezerwacje',
  panel: '/panel',
  forbidden: '/brak-dostepu',
} as const;

/** Paths of the panel's screens (staff, and administrators under `/panel/admin`), as in the sidebar of the design. */
export const PanelPaths = {
  dashboard: '/panel',
  reservations: '/panel/rezerwacje',
  issues: '/panel/wydania',
  returns: '/panel/zwroty',
  cars: '/panel/samochody',
  fleet: '/panel/flota',
  customers: '/panel/klienci',
  categories: '/panel/admin/kategorie',
  dictionaries: '/panel/admin/slowniki',
  users: '/panel/admin/uzytkownicy',
} as const;

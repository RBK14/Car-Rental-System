import type { Routes } from '@angular/router';

const placeholder = () => import('@core/layout/placeholder-page').then((m) => m.PlaceholderPage);

/** Administrator panel: categories and daily rates, fleet dictionaries, users and roles (CRS-24). */
export const adminRoutes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'kategorie' },
  {
    path: 'kategorie',
    title: 'admin.categories.title',
    loadComponent: placeholder,
    data: { task: 'CRS-24' },
  },
  {
    path: 'slowniki',
    title: 'admin.dictionaries.title',
    loadComponent: placeholder,
    data: { task: 'CRS-24' },
  },
  {
    path: 'uzytkownicy',
    title: 'admin.users.title',
    loadComponent: placeholder,
    data: { task: 'CRS-24' },
  },
];

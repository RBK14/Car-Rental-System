import type { Routes } from '@angular/router';

/** Administrator panel: categories and daily rates, fleet dictionaries, users and roles (CRS-24). */
export const adminRoutes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'kategorie' },
  {
    path: 'kategorie',
    title: 'admin.categories.title',
    loadComponent: () => import('./pages/categories-page').then((m) => m.CategoriesPage),
  },
  {
    path: 'slowniki',
    title: 'admin.dictionaries.title',
    loadComponent: () => import('./pages/dictionaries-page').then((m) => m.DictionariesPage),
  },
  {
    path: 'uzytkownicy',
    title: 'admin.users.title',
    loadComponent: () => import('./pages/users-page').then((m) => m.UsersPage),
  },
];

import type { Routes } from '@angular/router';

/** Routes of development and mock builds; production replaces this file. */
export const DEV_ROUTES: Routes = [
  { path: '_kit', loadChildren: () => import('./features/kit/kit.routes') },
];

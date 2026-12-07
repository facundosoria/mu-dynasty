import type { Routes } from '@angular/router';
import { Shell } from '@layout';
import { DEV_ROUTES } from './dev.routes';

export const APP_ROUTES: Routes = [
  {
    path: '',
    component: Shell,
    children: [
      { path: '', pathMatch: 'full', loadChildren: () => import('./features/home/home.routes') },
      {
        path: 'informacion',
        loadChildren: () => import('./features/information/information.routes'),
      },
      { path: 'noticias', loadChildren: () => import('./features/news/news.routes') },
      { path: 'ranking', loadChildren: () => import('./features/ranking/ranking.routes') },
      { path: 'descargas', loadChildren: () => import('./features/downloads/downloads.routes') },
      { path: 'registro', loadChildren: () => import('./features/register/register.routes') },
      { path: 'acceder', loadChildren: () => import('./features/sign-in/sign-in.routes') },
      { path: 'legal', loadChildren: () => import('./features/legal/legal.routes') },
      { path: 'wiki', loadChildren: () => import('./features/wiki/wiki.routes') },
      ...DEV_ROUTES,
      { path: '**', loadChildren: () => import('./features/not-found/not-found.routes') },
    ],
  },
];

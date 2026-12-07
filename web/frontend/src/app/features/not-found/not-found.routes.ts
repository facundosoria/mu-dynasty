import type { Routes } from '@angular/router';
import { NotFoundPage } from './not-found.page';

export default [
  {
    path: '',
    component: NotFoundPage,
    title: $localize`Página no encontrada`,
    data: { description: $localize`La página que buscás no existe.` },
  },
] satisfies Routes;

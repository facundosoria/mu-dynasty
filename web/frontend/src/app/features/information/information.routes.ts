import type { Routes } from '@angular/router';
import { InformationPage } from './information.page';

export default [
  {
    path: '',
    component: InformationPage,
    title: $localize`Información del servidor`,
    data: {
      description: $localize`Rates, versión, clases, eventos, comandos y reglas de MU Dynasty · Reforge.`,
    },
  },
] satisfies Routes;

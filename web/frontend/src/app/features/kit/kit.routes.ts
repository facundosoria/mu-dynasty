import type { Routes } from '@angular/router';
import { KitPage } from './kit.page';

export default [
  {
    path: '',
    component: KitPage,
    title: $localize`Kit de diseño`,
    data: { description: $localize`Tokens y componentes del sistema de diseño.` },
  },
] satisfies Routes;

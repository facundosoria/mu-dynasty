import type { Routes } from '@angular/router';
import { DownloadsPage } from './downloads.page';

export default [
  {
    path: '',
    component: DownloadsPage,
    title: $localize`Descargas`,
    data: {
      description: $localize`Descargá el cliente de MU Dynasty · Reforge para Windows, con requisitos y pasos de instalación.`,
    },
  },
] satisfies Routes;

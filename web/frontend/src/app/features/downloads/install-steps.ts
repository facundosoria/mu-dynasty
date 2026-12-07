import type { IconName } from '@shared/ui';

export interface InstallStep {
  readonly icon: IconName;
  readonly title: string;
  readonly text: string;
}

export const INSTALL_STEPS: readonly InstallStep[] = [
  {
    icon: 'download',
    title: $localize`Descargá`,
    text: $localize`Bajá el cliente completo desde el botón de arriba.`,
  },
  {
    icon: 'scroll',
    title: $localize`Descomprimí`,
    text: $localize`Extraé el archivo en una carpeta, por ejemplo C:\\Juegos\\MU Dynasty.`,
  },
  {
    icon: 'sword',
    title: $localize`Ejecutá`,
    text: $localize`Abrí el lanzador y elegí la resolución.`,
  },
  {
    icon: 'shield',
    title: $localize`Entrá`,
    text: $localize`Ingresá con tu usuario y contraseña.`,
  },
];

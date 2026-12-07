import type { Type } from '@angular/core';
import { ControlsSection } from './sections/controls/controls-section';
import { LayoutSection } from './sections/layout/layout-section';
import { MotionSection } from './sections/motion/motion-section';
import { PrimitivesSection } from './sections/primitives/primitives-section';
import { TokensSection } from './sections/tokens-section/tokens-section';
import { W4bKit } from './sections/w4b.kit';
import { W4cKit } from './sections/w4c.kit';
import { W4dKit } from './sections/w4d.kit';
import { ServerSection } from './sections/w4a.kit';

export interface KitSection {
  readonly id: string;
  readonly title: string;
  readonly component: Type<unknown>;
}

/** Each unit registers here the sections of its components. */
export const KIT_SECTIONS: readonly KitSection[] = [
  { id: 'tokens', title: $localize`Tokens`, component: TokensSection },
  { id: 'primitives', title: $localize`Primitivos`, component: PrimitivesSection },
  { id: 'controls', title: $localize`Controles`, component: ControlsSection },
  { id: 'movimiento', title: $localize`Movimiento`, component: MotionSection },
  { id: 'layout', title: $localize`Cáscara`, component: LayoutSection },
  { id: 'noticias', title: $localize`Noticias`, component: W4bKit },
  { id: 'ranking', title: $localize`Ranking`, component: W4cKit },
  { id: 'w4d', title: $localize`Eventos y preguntas`, component: W4dKit },
  { id: 'server', title: $localize`Servidor`, component: ServerSection },
];

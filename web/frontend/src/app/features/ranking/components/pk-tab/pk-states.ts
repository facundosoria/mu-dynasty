import type { PkState } from '@data-access/models';
import type { BadgeTone } from '@shared/ui';

export interface PkStateBadge {
  readonly label: string;
  readonly tone: BadgeTone;
  readonly solid: boolean;
}

function badge(label: string, tone: BadgeTone, solid = false): PkStateBadge {
  return { label, tone, solid };
}

export const PK_STATE_BADGES: Readonly<Record<PkState, PkStateBadge>> = {
  hero: badge($localize`Héroe`, 'success'),
  'light-hero': badge($localize`Héroe menor`, 'success'),
  commoner: badge($localize`Normal`, 'neutral'),
  warning: badge($localize`Advertencia`, 'warning'),
  'killer-1': badge($localize`Asesino`, 'rose'),
  'killer-2': badge($localize`Asesino buscado`, 'rose', true),
};

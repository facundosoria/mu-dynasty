import { formatNumber } from '@shared/util';
import { round1, type StatKey, type StatRow } from '../domain';
import { percent, signed } from '../shared/texts';

export const STAT_LABELS: Readonly<Record<StatKey, string>> = {
  minDamage: $localize`Daño mínimo`,
  maxDamage: $localize`Daño máximo`,
  weaponRise: $localize`Rise de arma`,
  magicRise: $localize`Rise mágico`,
  scepterRise: $localize`Scepter rise`,
  attackSpeed: $localize`Velocidad de ataque`,
  defense: $localize`Defensa base`,
  displayedDefense: $localize`Defensa mostrada`,
  defenseRate: $localize`Tasa de defensa`,
  durability: $localize`Durabilidad`,
  damageIncrease: $localize`Aumento de daño`,
  damageAbsorb: $localize`Absorción`,
  requiredLevel: $localize`Nivel requerido`,
  requiredStrength: $localize`Fuerza`,
  requiredAgility: $localize`Agilidad`,
  requiredEnergy: $localize`Energía`,
  requiredVitality: $localize`Vitalidad`,
  requiredLeadership: $localize`Comando`,
};

export interface StatText {
  readonly key: StatKey;
  readonly label: string;
  readonly value: string;
  /** The difference with +0, or null when there is none to tell. */
  readonly delta: string | null;
  readonly emphasis: 'highlight' | 'accent' | null;
}

/** A row of `computeStats` as the card writes it. */
export function statText({ key, value, delta, suffix, accent, highlight }: StatRow): StatText {
  const write = (text: string): string => (suffix ? `${text}${suffix}` : text);
  const difference = delta ? round1(delta) : 0;
  const accented = accent ? 'accent' : null;
  return {
    key,
    label: STAT_LABELS[key],
    value: suffix ? percent(value) : formatNumber(value),
    delta: difference ? write(signed(difference)) : null,
    emphasis: highlight ? 'highlight' : accented,
  };
}

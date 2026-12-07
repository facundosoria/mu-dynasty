import { formatNumber } from '@shared/util';
import { GROUP_KEYS, type ClassKey, type WikiItem } from '../domain';

export const CLASS_NAMES: Readonly<Record<ClassKey, string>> = {
  dw: 'Dark Wizard',
  dk: 'Dark Knight',
  elf: 'Fairy Elf',
  mg: 'Magic Gladiator',
  dl: 'Dark Lord',
  sum: 'Summoner',
  rf: 'Rage Fighter',
};

export const NONE = '—';

/** «DK MG», in the order of the data. */
export function classAbbreviations(classes: readonly ClassKey[]): string {
  return classes.map((key) => key.toUpperCase()).join(' ') || NONE;
}

export function classNames(classes: readonly ClassKey[]): string {
  return classes.map((key) => CLASS_NAMES[key]).join(' · ') || $localize`Sin clase`;
}

const GROUP_TEXTS = new Map<string, string>([
  [GROUP_KEYS.noClass, $localize`Sin clase`],
  [GROUP_KEYS.noFamily, $localize`Sin familia`],
  [GROUP_KEYS.noSet, $localize`Fuera de set`],
  [GROUP_KEYS.all, $localize`Todos`],
]);

/** The heading of a group of the catalog that is not a tier. */
export function groupText(key: string): string {
  return GROUP_TEXTS.get(key) ?? key;
}

export function signed(value: number): string {
  return value > 0 ? `+${formatNumber(value)}` : formatNumber(value);
}

export function percent(value: number): string {
  return `${formatNumber(value)}%`;
}

const TWO_DECIMALS = new Intl.NumberFormat('es-AR', {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

export function multiplier(value: number): string {
  return `×${TWO_DECIMALS.format(value)}`;
}

/** What the set bonus does to the defense rate, at any level, as the old wiki states it. */
export const SET_DEFENSE_RATE_MULTIPLIER = 1.1;

const REQUIREMENT_NAMES = [
  ['level', $localize`Nivel`],
  ['strength', $localize`Fuerza`],
  ['agility', $localize`Agilidad`],
  ['energy', $localize`Energía`],
  ['leadership', $localize`Comando`],
] as const;

/** The requirements of an orb or a scroll in one line. */
export function orbRequirements({ requirements }: WikiItem): string {
  const parts = REQUIREMENT_NAMES.flatMap(([key, name]) => {
    const value = requirements[key];
    return value ? [`${name} ${formatNumber(value)}`] : [];
  });
  return parts.join(' · ') || $localize`Sin requisitos`;
}

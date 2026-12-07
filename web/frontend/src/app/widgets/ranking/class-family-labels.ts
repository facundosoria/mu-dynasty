import type { ClassFamily } from '@data-access/models';

/** The name of each class family. The only source: the wiki uses it too. */
export const CLASS_FAMILY_LABELS: Readonly<Record<ClassFamily, string>> = {
  dw: 'Dark Wizard',
  dk: 'Dark Knight',
  elf: 'Fairy Elf',
  mg: 'Magic Gladiator',
  dl: 'Dark Lord',
  sum: 'Summoner',
  rf: 'Rage Fighter',
};

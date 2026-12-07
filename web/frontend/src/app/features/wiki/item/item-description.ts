import { formatNumber } from '@shared/util';
import { armorDefense, dealsDamage, weaponDamage, type WikiItem, type WikiTables } from '../domain';
import { CLASS_NAMES, orbRequirements } from '../shared/texts';

const CLASS_LIST = new Intl.ListFormat('es-AR', { style: 'long', type: 'conjunction' });

function mainFigure(tables: WikiTables, item: WikiItem): string {
  if (item.kind === 'orb') return $localize`Requisitos: ${orbRequirements(item)}.`;
  if (dealsDamage(item)) {
    const { min, max } = weaponDamage(tables, item, 0, false, false, 0);
    return $localize`Daño ${formatNumber(min)}–${formatNumber(max)} a +0.`;
  }
  if ('defense' in item && item.defense) {
    const defense = armorDefense(tables, item, 0, false, false, 0);
    return $localize`Defensa ${formatNumber(defense)} a +0.`;
  }
  return $localize`Durabilidad ${formatNumber(item.durability)} a +0.`;
}

/** The description of the page of an item, for search engines and shared links. */
export function itemDescription(tables: WikiTables, item: WikiItem): string {
  const classes = CLASS_LIST.format(item.classes.map((key) => CLASS_NAMES[key]));
  const kind = item.weaponType.toLowerCase();
  const who = classes ? $localize` para ${classes}` : '';
  const head = $localize`${item.name}\: ${kind} de tier ${item.tier}${who}.`;
  const tail = item.kind === 'orb' ? '' : $localize` Mirá sus valores de +0 a +15.`;
  return `${head} ${mainFigure(tables, item)}${tail}`;
}

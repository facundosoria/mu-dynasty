import { Component, computed, input } from '@angular/core';
import { Badge, Card } from '@shared/ui';
import { formatNumber } from '@shared/util';
import { ItemIcon } from '@widgets/wiki';
import {
  BASE_CONFIG,
  dealsDamage,
  iconPath,
  round1,
  weaponRise,
  type WikiItem,
  type WikiTables,
} from '../../domain';
import { classAbbreviations, orbRequirements, percent } from '../../shared/texts';
import { itemPath } from '../../shared/wiki-paths';

/** The one fact a card of the catalog shows about an item. */
export function mainFact(item: WikiItem): string {
  if (item.kind === 'orb') return orbRequirements(item);
  if (dealsDamage(item)) {
    return $localize`Daño ${formatNumber(item.minDamage)}–${formatNumber(item.maxDamage)}`;
  }
  if ('defense' in item && item.defense) return $localize`Defensa ${formatNumber(item.defense)}`;
  return $localize`Durabilidad ${formatNumber(item.durability)}`;
}

/** An item of the catalog; the whole card leads to its page. */
@Component({
  selector: 'mu-item-card',
  imports: [Badge, Card, ItemIcon],
  templateUrl: './item-card.html',
  styleUrl: './item-card.css',
})
export class ItemCard {
  readonly item = input.required<WikiItem>();
  readonly tables = input.required<WikiTables>();

  protected readonly href = computed(() => itemPath(this.item()));
  protected readonly icon = computed(() => iconPath(this.item(), BASE_CONFIG));
  protected readonly fact = computed(() => mainFact(this.item()));
  protected readonly classes = computed(() => classAbbreviations(this.item().classes));
  protected readonly rise = computed(() => {
    const rise = weaponRise(this.tables(), this.item(), 0, false, false);
    return rise ? `+${percent(round1(rise))}` : null;
  });
}

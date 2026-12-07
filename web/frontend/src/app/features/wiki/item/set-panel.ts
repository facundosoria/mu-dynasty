import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button, Panel } from '@shared/ui';
import { ItemIcon, ItemLink } from '@widgets/wiki';
import {
  BASE_CONFIG,
  iconPath,
  setBonusMultiplier,
  type ItemSet,
  type WikiItem,
  type WikiTables,
} from '../domain';
import { SET_DEFENSE_RATE_MULTIPLIER, multiplier } from '../shared/texts';
import { setPath } from '../shared/wiki-paths';

/** The comparator opens at the level of the item, never below the one where the bonus starts. */
export function comparatorLevel(tables: WikiTables, level: number): number {
  return Math.max(level, tables.setBonusMinimumLevel);
}

/** The armor set an item belongs to, and its bonus at the chosen level. */
@Component({
  selector: 'mu-set-panel',
  imports: [Button, ItemIcon, ItemLink, Panel, RouterLink],
  templateUrl: './set-panel.html',
  styleUrl: './set-panel.css',
})
export class SetPanel {
  readonly set = input.required<ItemSet>();
  readonly itemsById = input.required<ReadonlyMap<string, WikiItem>>();
  readonly tables = input.required<WikiTables>();
  readonly level = input.required<number>();

  protected readonly pieces = computed(() => {
    const config = { ...BASE_CONFIG, level: this.level() };
    return this.set()
      .pieces.flatMap((id) => this.itemsById().get(id) ?? [])
      .map((item) => ({ item, icon: iconPath(item, config) }));
  });
  protected readonly bonus = computed(() =>
    multiplier(setBonusMultiplier(this.tables(), this.level())),
  );
  protected readonly defenseRate = multiplier(SET_DEFENSE_RATE_MULTIPLIER);
  protected readonly path = computed(() => setPath(this.set()));
  protected readonly query = computed(() => ({
    nivel: comparatorLevel(this.tables(), this.level()),
  }));
}

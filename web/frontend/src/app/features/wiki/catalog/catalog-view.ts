import { Component, computed, inject, linkedSignal, signal, viewChild } from '@angular/core';
import {
  Breadcrumbs,
  Button,
  Drawer,
  EmptyState,
  Field,
  SearchInput,
  SectionHeader,
  Select,
  type Breadcrumb,
} from '@shared/ui';
import { formatNumber } from '@shared/util';
import type { Grouping, ItemGroup } from '../domain';
import { groupText } from '../shared/texts';
import { WIKI_PATH } from '../shared/wiki-paths';
import { useShortcuts } from '../shared/wiki-shortcuts';
import { CatalogFiltersPanel } from './catalog-filters';
import { CatalogStore, GROUPINGS } from './catalog.store';
import { ItemGrid } from './item-grid';

export const GROUPING_NAMES: Readonly<Record<Grouping, string>> = {
  tier: $localize`Tier`,
  class: $localize`Clase`,
  type: $localize`Tipo`,
  family: $localize`Familia`,
  set: $localize`Set`,
  group: $localize`Grupo`,
  none: $localize`Sin agrupar`,
};

/** The groups drawn at once; the rest wait to come near the screen. */
const EAGER_GROUPS = 2;

@Component({
  selector: 'mu-catalog-view',
  imports: [
    Breadcrumbs,
    Button,
    CatalogFiltersPanel,
    Drawer,
    EmptyState,
    Field,
    ItemGrid,
    SearchInput,
    SectionHeader,
    Select,
  ],
  host: { class: 'mu-stack' },
  templateUrl: './catalog-view.html',
  styleUrl: './catalog-view.css',
})
export class CatalogView {
  protected readonly store = inject(CatalogStore);
  protected readonly data = this.store.wiki.data;
  protected readonly groupings = GROUPINGS;
  protected readonly groupingNames = GROUPING_NAMES;
  protected readonly eagerGroups = EAGER_GROUPS;
  protected readonly drawerOpen = signal(false);

  protected readonly crumbs: readonly Breadcrumb[] = [
    { label: $localize`Wiki`, href: WIKI_PATH },
    { label: $localize`Catálogo`, href: null },
  ];

  /** What is typed, which reaches the address once the typing pauses. */
  protected readonly draft = linkedSignal(() => this.store.query());

  protected readonly summary = computed(() => {
    const data = this.data();
    if (!data) return '';
    const [day] = data.generatedAt.split(' ');
    return $localize`Equipo, orbes y pergaminos del servidor: ${formatNumber(data.sets.length)} sets de armadura y ${formatNumber(data.ancientSets.length)} sets ancient. Datos del ${day ?? ''}.`;
  });

  private readonly search = viewChild.required(SearchInput);

  constructor() {
    useShortcuts({
      '/': () => {
        this.search().focus();
      },
    });
  }

  protected heading(group: ItemGroup): string {
    if (group.tier === null) return groupText(group.key);
    const label = this.data()?.tierLabels[group.tier - 1] ?? group.key;
    return `T${String(group.tier)} · ${label}`;
  }

  protected regroup(value: string): void {
    const grouping = GROUPINGS.find((candidate) => candidate === value);
    if (grouping) this.store.setGrouping(grouping);
  }

  protected clear(): void {
    this.draft.set('');
    this.store.clear();
  }
}

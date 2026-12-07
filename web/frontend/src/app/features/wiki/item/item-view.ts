import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Alert, Badge, Breadcrumbs, Button, EmptyState, Panel, type Breadcrumb } from '@shared/ui';
import { formatNumber } from '@shared/util';
import { ItemIcon } from '@widgets/wiki';
import { LineChart, type ChartSeries } from '../components/line-chart/line-chart';
import { MAX_LEVEL, itemSlug, round1, type LevelRow } from '../domain';
import { classNames, orbRequirements } from '../shared/texts';
import { answerNotFound, describePage, followCanonicalPath } from '../shared/page-meta';
import { WIKI_PATH, itemPath } from '../shared/wiki-paths';
import { Calculation, excellentShare } from './calculation';
import { itemDescription } from './item-description';
import { ItemSimulatorStore } from './item-simulator.store';
import { LevelTableView } from './level-table-view';
import { SetPanel } from './set-panel';
import { SimulatorControls } from './simulator-controls';
import { StatGrid } from './stat-grid';

const MEASURES: Readonly<Record<LevelRow['kind'], string>> = {
  damage: $localize`Daño máximo`,
  defense: $localize`Defensa`,
  rise: $localize`Rise`,
};

@Component({
  selector: 'mu-item-view',
  imports: [
    Alert,
    Badge,
    Breadcrumbs,
    Button,
    Calculation,
    EmptyState,
    ItemIcon,
    LevelTableView,
    LineChart,
    Panel,
    RouterLink,
    SetPanel,
    SimulatorControls,
    StatGrid,
  ],
  host: { class: 'mu-stack' },
  templateUrl: './item-view.html',
  styleUrl: './item-view.css',
})
export class ItemView {
  protected readonly store = inject(ItemSimulatorStore);
  protected readonly data = this.store.wiki.data;
  protected readonly itemsById = this.store.wiki.itemsById;
  protected readonly catalogPath = WIKI_PATH;

  protected readonly crumbs = computed((): readonly Breadcrumb[] => {
    const item = this.store.item();
    return [
      { label: $localize`Wiki`, href: WIKI_PATH },
      { label: item?.groupName ?? '', href: null },
      { label: item?.name ?? '', href: null },
    ];
  });

  protected readonly quality = computed(() => {
    const { excellent, ancient } = this.store.config();
    if (ancient) return 'ancient';
    return excellent ? 'excellent' : null;
  });

  protected readonly classes = computed(() => classNames(this.store.item()?.classes ?? []));

  protected readonly requirements = computed(() => {
    const item = this.store.item();
    return item ? orbRequirements(item) : '';
  });

  /** What excellent is worth at this level, or would be. */
  protected readonly excellentNote = computed(() => {
    const data = this.data();
    if (!data) return '';
    const { level } = this.store.config();
    const now = excellentShare(data.tables, level);
    const from = excellentShare(data.tables, 0);
    const to = excellentShare(data.tables, MAX_LEVEL);
    return this.quality()
      ? $localize`El excellent suma ${now} del valor propio del item en +${level} (va de ${from} en +0 a ${to} en +${MAX_LEVEL}).`
      : $localize`Con Excellent sumaría ${now} del valor propio del item en +${level} (va de ${from} en +0 a ${to} en +${MAX_LEVEL}).`;
  });

  /** The line of the progression, or null for an item that has nothing to grow. */
  protected readonly chart = computed(() => {
    const [first] = this.store.levelTable();
    const values = this.store.progression();
    if (!first || values.length === 0) return null;
    const name = MEASURES[first.kind];
    const from = formatNumber(round1(values[0] ?? 0));
    const to = formatNumber(round1(values.at(-1) ?? 0));
    const series: readonly ChartSeries[] = [{ name, values }];
    const label = $localize`${name} de +0 a +${MAX_LEVEL}\: de ${from} a ${to}.`;
    return { series, label };
  });

  constructor() {
    followCanonicalPath(
      computed(() => {
        const item = this.store.item();
        return item && this.store.slug() !== itemSlug(item) ? itemPath(item) : null;
      }),
    );
    answerNotFound(computed(() => this.data() !== null && this.store.item() === null));
    describePage(
      computed(() => {
        const data = this.data();
        const item = this.store.item();
        if (!data || !item) return null;
        const description = itemDescription(data.tables, item);
        return { title: item.name, description, path: itemPath(item) };
      }),
    );
  }
}

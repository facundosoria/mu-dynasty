import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import {
  Breadcrumbs,
  Button,
  EmptyState,
  Field,
  Panel,
  Select,
  Table,
  type Breadcrumb,
} from '@shared/ui';
import { formatNumber } from '@shared/util';
import { ItemIcon, ItemLink } from '@widgets/wiki';
import { LevelSlider } from '../components/level-slider/level-slider';
import { LineChart, type ChartSeries } from '../components/line-chart/line-chart';
import { BASE_CONFIG, MAX_LEVEL, iconPath, setSlug, type ItemSet } from '../domain';
import {
  answerNotFound,
  describePage,
  followCanonicalPath,
  type PageMeta,
} from '../shared/page-meta';
import { SET_DEFENSE_RATE_MULTIPLIER, classAbbreviations, multiplier } from '../shared/texts';
import { SETS_PATH, WIKI_PATH, setPath } from '../shared/wiki-paths';
import { SetBar } from './set-bar';
import { SetComparatorStore } from './set-comparator.store';

export function setOption(set: ItemSet): string {
  return $localize`T${set.tier} · ${set.name} (${set.pieceCount} piezas) · ${classAbbreviations(set.classes)}`;
}

@Component({
  selector: 'mu-set-view',
  imports: [
    Breadcrumbs,
    Button,
    EmptyState,
    Field,
    ItemIcon,
    ItemLink,
    LevelSlider,
    LineChart,
    Panel,
    RouterLink,
    Select,
    SetBar,
    Table,
  ],
  host: { class: 'mu-stack' },
  templateUrl: './set-view.html',
  styleUrl: './set-view.css',
})
export class SetView {
  protected readonly store = inject(SetComparatorStore);
  protected readonly setsPath = SETS_PATH;
  protected readonly optionText = setOption;
  protected readonly format = formatNumber;
  protected readonly multiplier = multiplier;
  protected readonly defenseRate = multiplier(SET_DEFENSE_RATE_MULTIPLIER);
  protected readonly minimum = computed(
    () => this.store.wiki.data()?.tables.setBonusMinimumLevel ?? 0,
  );

  protected readonly heading = computed(() => {
    const set = this.store.set();
    return this.store.slug() === null || !set
      ? $localize`Comparador de sets`
      : $localize`Set ${set.name}`;
  });

  protected readonly crumbs = computed((): readonly Breadcrumb[] => [
    { label: $localize`Wiki`, href: WIKI_PATH },
    { label: $localize`Sets`, href: SETS_PATH },
    { label: this.store.set()?.name ?? '', href: null },
  ]);

  protected readonly pieces = computed(() => {
    const comparison = this.store.comparison();
    const config = { ...BASE_CONFIG, level: comparison?.level ?? 0 };
    return (comparison?.pieces ?? []).map(({ item, defense }) => ({
      item,
      defense: formatNumber(defense),
      icon: iconPath(item, config),
    }));
  });

  protected readonly gain = computed(() => {
    const comparison = this.store.comparison();
    if (!comparison) return '';
    const { bonusDefense, multiplier: factor } = comparison;
    if (bonusDefense <= 0) return $localize`Sin bonus: necesita +${this.minimum()}.`;
    const share = Math.round((factor - 1) * 100);
    return $localize`+${formatNumber(bonusDefense)} de defensa (+${share}%).`;
  });

  protected readonly series = computed((): readonly ChartSeries[] => {
    const comparison = this.store.comparison();
    if (!comparison) return [];
    return [
      { name: $localize`Piezas sueltas`, values: comparison.looseSeries },
      { name: $localize`Set completo`, values: comparison.setSeries },
    ];
  });

  protected readonly chartLabel = computed(() => {
    const [loose, complete] = this.series().map(({ values }) => ({
      from: formatNumber(values[0] ?? 0),
      to: formatNumber(values.at(-1) ?? 0),
    }));
    if (!loose || !complete) return '';
    return $localize`Defensa de +0 a +${MAX_LEVEL}\: piezas sueltas de ${loose.from} a ${loose.to}; set completo de ${complete.from} a ${complete.to}.`;
  });

  constructor() {
    followCanonicalPath(
      computed(() => {
        const slug = this.store.slug();
        const set = this.store.set();
        return slug !== null && set && slug !== setSlug(set) ? setPath(set) : null;
      }),
    );
    answerNotFound(computed(() => this.store.wiki.ready() && this.store.set() === null));
    describePage(computed(() => this.meta()));
  }

  private meta(): PageMeta | null {
    const set = this.store.set();
    if (!set) return null;
    return {
      title: this.heading(),
      description: $localize`Set ${set.name}\: ${set.pieceCount} piezas de tier ${set.tier}. Compará la defensa de las piezas sueltas con el set completo de +0 a +${MAX_LEVEL}.`,
      path: this.store.slug() === null ? SETS_PATH : setPath(set),
    };
  }
}

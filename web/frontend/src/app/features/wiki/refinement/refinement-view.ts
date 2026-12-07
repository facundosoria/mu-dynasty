import { Component, computed, inject } from '@angular/core';
import { WikiDataStore } from '@data-access/wiki';
import { Alert, Breadcrumbs, Table, type Breadcrumb } from '@shared/ui';
import { formatNumber } from '@shared/util';
import { LineChart } from '../components/line-chart/line-chart';
import { refinementCurve, type RisePoints, type TierRise } from '../domain';
import { percent } from '../shared/texts';
import { WIKI_PATH } from '../shared/wiki-paths';

export function dropRange({ minimumDropLevel, maximumDropLevel }: TierRise): string {
  const from = formatNumber(minimumDropLevel);
  return maximumDropLevel === null ? `${from}+` : `${from} – ${formatNumber(maximumDropLevel)}`;
}

function rises({ at0, at13, at15 }: RisePoints): readonly string[] {
  return [at0, at13, at15].map(percent);
}

@Component({
  selector: 'mu-refinement-view',
  imports: [Alert, Breadcrumbs, LineChart, Table],
  host: { class: 'mu-stack' },
  templateUrl: './refinement-view.html',
  styleUrl: './refinement-view.css',
})
export class RefinementView {
  private readonly wiki = inject(WikiDataStore);

  protected readonly crumbs: readonly Breadcrumb[] = [
    { label: $localize`Wiki`, href: WIKI_PATH },
    { label: $localize`Refinamiento`, href: null },
  ];

  protected readonly curve = computed(() => {
    const data = this.wiki.data();
    return data ? refinementCurve(data.tables, data.tierLabels) : null;
  });

  protected readonly series = computed(() =>
    (this.curve()?.series ?? []).map(({ tier, label, values }) => ({
      name: $localize`Tier ${tier} · ${label}`,
      values,
    })),
  );

  protected readonly chartLabel = computed(() => {
    const series = this.curve()?.series ?? [];
    const last = formatNumber(Math.round(series.at(-1)?.values.at(-1) ?? 0));
    return $localize`Rise físico total por tier, de +0 a +15: ${series.length} curvas que suben cada vez más rápido; el tier más alto llega a ${last}% en +15.`;
  });

  protected readonly tiers = computed(() =>
    (this.curve()?.tiers ?? []).map((tier) => ({
      tier: tier.tier,
      drop: dropRange(tier),
      figures: [...rises(tier.weapon), ...rises(tier.magic)],
    })),
  );

  protected readonly factors = computed(() =>
    (this.curve()?.excellentFactors ?? []).map((factor) => ({
      level: factor.level,
      percent: percent(factor.percent),
    })),
  );

  protected readonly cap = computed(() => percent(this.curve()?.damageIncreaseCapPercent ?? 0));
}

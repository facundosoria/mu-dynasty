import { Component, booleanAttribute, computed, input } from '@angular/core';
import { Table } from '@shared/ui';
import { formatNumber } from '@shared/util';
import { LEVELS, round1 } from '../../domain';
import { CHART, chartGeometry, polylinePoints, xOfLevel } from './chart-geometry';
import { seriesStyle } from './series-styles';

export interface ChartSeries {
  readonly name: string;
  /** From +0 to +15. */
  readonly values: readonly number[];
}

/** Lines over the sixteen levels of an item. */
@Component({
  selector: 'mu-line-chart',
  imports: [Table],
  templateUrl: './line-chart.html',
  styleUrl: './line-chart.css',
})
export class LineChart {
  readonly series = input.required<readonly ChartSeries[]>();
  /** What the chart shows, in words. */
  readonly label = input.required<string>();
  /** The level to point out, or null. */
  readonly mark = input<number | null>(null);
  /** Lists the series under the chart, each with its stroke and marker. */
  readonly legend = input(false, { transform: booleanAttribute });
  /** Adds the values as a table for who cannot see the lines, when the page has none. */
  readonly table = input(false, { transform: booleanAttribute });

  protected readonly view = `0 0 ${String(CHART.width)} ${String(CHART.height)}`;
  protected readonly left = CHART.padding;
  protected readonly right = CHART.width - CHART.padding;
  protected readonly top = CHART.padding;
  protected readonly bottom = CHART.height - CHART.padding;
  protected readonly levels = LEVELS;

  private readonly geometry = computed(() =>
    chartGeometry(this.series().map((series) => series.values)),
  );

  protected readonly grid = computed(() => this.geometry().grid);

  protected readonly lines = computed(() =>
    this.series().map((series, index) => {
      const points = this.geometry().lines[index] ?? [];
      return {
        name: series.name,
        index,
        ...seriesStyle(index),
        path: polylinePoints(points),
        points,
        values: series.values.map((value) => formatNumber(round1(value))),
      };
    }),
  );

  protected readonly marked = computed(() => {
    const level = this.mark();
    if (level === null) return null;
    const point = this.geometry().lines.at(-1)?.[level];
    return point ? { x: xOfLevel(level), y: point.y } : null;
  });
}

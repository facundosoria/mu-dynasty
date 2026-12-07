import { MAX_LEVEL } from '../../domain';

export const CHART = { width: 560, height: 200, padding: 16 } as const;

/** Room left over the highest value. */
const HEADROOM = 1.08;
const GRID_SHARES: readonly number[] = [0, 0.25, 0.5, 0.75, 1];

export interface Point {
  readonly x: number;
  readonly y: number;
}

export interface ChartGeometry {
  readonly lines: readonly (readonly Point[])[];
  /** The heights of the horizontal rules. */
  readonly grid: readonly number[];
}

export function xOfLevel(level: number): number {
  return CHART.padding + (level * (CHART.width - 2 * CHART.padding)) / MAX_LEVEL;
}

/** Where each series of values from +0 to +15 goes, all on one scale that starts at zero. */
export function chartGeometry(series: readonly (readonly number[])[]): ChartGeometry {
  const top = Math.max(...series.flat(), 1) * HEADROOM;
  const inner = CHART.height - 2 * CHART.padding;
  const y = (value: number): number => CHART.height - CHART.padding - (value / top) * inner;
  return {
    lines: series.map((values) =>
      values.map((value, level) => ({ x: xOfLevel(level), y: y(value) })),
    ),
    grid: GRID_SHARES.map((share) => CHART.padding + share * inner),
  };
}

export function polylinePoints(points: readonly Point[]): string {
  return points.map(({ x, y }) => `${x.toFixed(2)},${y.toFixed(2)}`).join(' ');
}

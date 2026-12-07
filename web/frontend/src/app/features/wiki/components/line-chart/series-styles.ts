/**
 * How the series of a chart are told apart: besides its colour (in the style sheet, by
 * `data-series`), each has its own stroke and its own marker.
 */
export interface SeriesStyle {
  readonly dashes: string | null;
  /** A path of a marker centred on the origin. */
  readonly marker: string;
}

const CIRCLE = 'M-3.5 0a3.5 3.5 0 1 0 7 0a3.5 3.5 0 1 0-7 0Z';
const SQUARE = 'M-3 -3H3V3H-3Z';
const DIAMOND = 'M0 -4.5L4.5 0L0 4.5L-4.5 0Z';
const TRIANGLE_UP = 'M0 -4L4 3.5H-4Z';
const TRIANGLE_DOWN = 'M0 4L4 -3.5H-4Z';
const BAR = 'M-4.5 -1.5H4.5V1.5H-4.5Z';
const PLUS = 'M-1.5 -4.5H1.5V-1.5H4.5V1.5H1.5V4.5H-1.5V1.5H-4.5V-1.5H-1.5Z';

export const SERIES_STYLES: readonly SeriesStyle[] = [
  { dashes: null, marker: CIRCLE },
  { dashes: '8 4', marker: SQUARE },
  { dashes: '2 3', marker: DIAMOND },
  { dashes: '12 4 2 4', marker: TRIANGLE_UP },
  { dashes: '5 3', marker: TRIANGLE_DOWN },
  { dashes: '14 6', marker: BAR },
  { dashes: '1 5 8 5', marker: PLUS },
];

export function seriesStyle(index: number): SeriesStyle {
  return SERIES_STYLES[index % SERIES_STYLES.length] ?? { dashes: null, marker: CIRCLE };
}

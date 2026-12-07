import { DEFAULT_LOCALE, DEFAULT_TIME_ZONE } from './locale';

export type DateStyle = 'short' | 'long' | 'day-month';

const DATE_STYLES: Record<DateStyle, Intl.DateTimeFormatOptions> = {
  short: { day: '2-digit', month: '2-digit', year: 'numeric' },
  long: { day: 'numeric', month: 'long', year: 'numeric' },
  'day-month': { day: 'numeric', month: 'long' },
};

const TIME: Intl.DateTimeFormatOptions = { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' };

const SECOND_MS = 1000;
const MINUTE_MS = 60 * SECOND_MS;
const HOUR_MS = 60 * MINUTE_MS;
const DAY_MS = 24 * HOUR_MS;
const MONTH_MS = 30 * DAY_MS;
const YEAR_MS = 365 * DAY_MS;

/** Units of a relative time, largest first, with the width that reads well for each. */
const RELATIVE_UNITS: readonly {
  readonly ms: number;
  readonly unit: Intl.RelativeTimeFormatUnit;
  readonly style: Intl.RelativeTimeFormatStyle;
}[] = [
  { ms: YEAR_MS, unit: 'year', style: 'long' },
  { ms: MONTH_MS, unit: 'month', style: 'long' },
  { ms: DAY_MS, unit: 'day', style: 'long' },
  { ms: HOUR_MS, unit: 'hour', style: 'short' },
  { ms: MINUTE_MS, unit: 'minute', style: 'short' },
];

function format(
  iso: string,
  options: Intl.DateTimeFormatOptions,
  timeZone: string,
  locale: string,
): string {
  return new Intl.DateTimeFormat(locale, { ...options, timeZone }).format(new Date(iso));
}

export function formatDate(
  iso: string,
  style: DateStyle,
  timeZone: string = DEFAULT_TIME_ZONE,
  locale: string = DEFAULT_LOCALE,
): string {
  return format(iso, DATE_STYLES[style], timeZone, locale);
}

export function formatTime(
  iso: string,
  timeZone: string = DEFAULT_TIME_ZONE,
  locale: string = DEFAULT_LOCALE,
): string {
  return format(iso, TIME, timeZone, locale);
}

/** How long ago, or how far ahead, an instant is: «hace 3 min». */
export function formatRelative(
  iso: string,
  nowMs: number,
  locale: string = DEFAULT_LOCALE,
): string {
  const delta = Date.parse(iso) - nowMs;
  const match = RELATIVE_UNITS.find(({ ms }) => Math.abs(delta) >= ms);
  if (!match) {
    return new Intl.RelativeTimeFormat(locale, { numeric: 'auto' }).format(0, 'second');
  }
  const amount = Math.trunc(delta / match.ms);
  return new Intl.RelativeTimeFormat(locale, { style: match.style }).format(amount, match.unit);
}

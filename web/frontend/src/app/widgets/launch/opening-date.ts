import { formatDate, formatTime } from '@shared/util';

export interface OpeningDate {
  /** Day of the month, in two digits. */
  readonly day: string;
  /** Name of the month and the year, for example «enero 2027». */
  readonly monthYear: string;
}

/** The pieces of a date the way the approved design sets them apart. */
export function openingDate(iso: string, timeZone: string): OpeningDate {
  const [day = ''] = formatDate(iso, 'short', timeZone).split('/');
  // The long form of es-AR is «15 de enero de 2027».
  const [, month = '', year = ''] = formatDate(iso, 'long', timeZone).split(' de ');
  return { day, monthYear: `${month} ${year}` };
}

/** Whether two instants fall on the same calendar day of the zone of the server. */
export function isSameDay(first: string, second: string): boolean {
  return formatDate(first, 'short') === formatDate(second, 'short');
}

/** «15 de enero, 21:00», in the zone of the server. */
export function dayAndTime(iso: string): string {
  return `${formatDate(iso, 'day-month')}, ${formatTime(iso)}`;
}

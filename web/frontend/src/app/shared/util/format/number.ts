import { DEFAULT_LOCALE } from './locale';

const BYTE_UNITS = ['B', 'KB', 'MB', 'GB', 'TB'] as const;
const BYTES_PER_UNIT = 1024;

export function formatNumber(n: number, locale: string = DEFAULT_LOCALE): string {
  return new Intl.NumberFormat(locale).format(n);
}

/** A size in binary units with at most one decimal: «1,8 GB». */
export function formatBytes(bytes: number, locale: string = DEFAULT_LOCALE): string {
  let size = Math.max(0, bytes);
  let unit = 0;
  // Rounding first avoids «1.024 KB».
  while (Math.round(size * 10) / 10 >= BYTES_PER_UNIT && unit < BYTE_UNITS.length - 1) {
    size /= BYTES_PER_UNIT;
    unit += 1;
  }
  const amount = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 }).format(size);
  return `${amount} ${BYTE_UNITS[unit] ?? 'B'}`;
}

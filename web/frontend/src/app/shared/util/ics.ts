export interface IcsEvent {
  readonly uid: string;
  readonly title: string;
  readonly description: string;
  /** ISO 8601 instant. */
  readonly startsAt: string;
  readonly durationMinutes: number;
  readonly url: string;
}

const MAX_LINE_OCTETS = 75;
const MINUTE_MS = 60_000;
const CRLF = '\r\n';

/** A TEXT value of RFC 5545 §3.3.11. */
function escapeText(value: string): string {
  return value
    .replace(/\\/g, '\\\\')
    .replace(/;/g, '\\;')
    .replace(/,/g, '\\,')
    .replace(/\r\n|\r|\n/g, '\\n');
}

/** `20270116T000000Z`. */
function toUtcStamp(ms: number): string {
  return new Date(ms)
    .toISOString()
    .replace(/[-:]/g, '')
    .replace(/\.\d{3}/, '');
}

/** Splits a content line so that no line exceeds 75 octets, never inside a character. */
function fold(line: string): string {
  const encoder = new TextEncoder();
  const lines: string[] = [];
  let current = '';
  let octets = 0;
  for (const character of line) {
    const size = encoder.encode(character).length;
    if (octets + size > MAX_LINE_OCTETS) {
      lines.push(current);
      // The leading space of a continuation line counts towards its length.
      current = ' ';
      octets = 1;
    }
    current += character;
    octets += size;
  }
  lines.push(current);
  return lines.join(CRLF);
}

/**
 * A calendar file with one event (RFC 5545). The stamp is the start of the event, so the
 * same input always gives the same file.
 */
export function buildIcs(event: IcsEvent): string {
  const start = Date.parse(event.startsAt);
  const lines = [
    'BEGIN:VCALENDAR',
    'VERSION:2.0',
    'PRODID:-//MU Dynasty//Web//ES',
    'CALSCALE:GREGORIAN',
    'METHOD:PUBLISH',
    'BEGIN:VEVENT',
    `UID:${escapeText(event.uid)}`,
    `DTSTAMP:${toUtcStamp(start)}`,
    `DTSTART:${toUtcStamp(start)}`,
    `DTEND:${toUtcStamp(start + event.durationMinutes * MINUTE_MS)}`,
    `SUMMARY:${escapeText(event.title)}`,
    `DESCRIPTION:${escapeText(event.description)}`,
    `URL:${event.url.replace(/[\r\n]/g, '')}`,
    'END:VEVENT',
    'END:VCALENDAR',
  ];
  return lines.map(fold).join(CRLF) + CRLF;
}

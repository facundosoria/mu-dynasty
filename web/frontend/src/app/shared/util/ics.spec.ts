import { buildIcs, type IcsEvent } from './ics';

const EVENT: IcsEvent = {
  uid: 'launch@mudynasty',
  title: 'Gran apertura',
  description: 'Apertura del servidor',
  startsAt: '2026-12-31T23:30:00Z',
  durationMinutes: 60,
  url: 'https://mudynasty.example/',
};

const unfold = (ics: string): string => ics.replace(/\r\n /g, '');

describe('buildIcs', () => {
  it('writes one event between the calendar markers with CRLF endings', () => {
    const lines = buildIcs(EVENT).split('\r\n');

    expect(lines[0]).toBe('BEGIN:VCALENDAR');
    expect(lines).toContain('BEGIN:VEVENT');
    expect(lines.at(-2)).toBe('END:VCALENDAR');
    expect(lines.at(-1)).toBe('');
    expect(lines.some((line) => line.includes('\n'))).toBe(false);
  });

  it('writes the start and the end in UTC, across the end of the year', () => {
    const ics = buildIcs(EVENT);

    expect(ics).toContain('DTSTART:20261231T233000Z');
    expect(ics).toContain('DTEND:20270101T003000Z');
    expect(ics).toContain('DTSTAMP:20261231T233000Z');
  });

  it('escapes backslashes, semicolons, commas and new lines', () => {
    const ics = buildIcs({ ...EVENT, description: 'a\\b; c, d\ne\r\nf' });

    expect(ics).toContain('DESCRIPTION:a\\\\b\\; c\\, d\\ne\\nf\r\n');
  });

  it('does not let the address start a new property', () => {
    const ics = buildIcs({ ...EVENT, url: 'https://mudynasty.example/\r\nATTENDEE:x' });

    expect(ics).toContain('URL:https://mudynasty.example/ATTENDEE:x\r\n');
  });

  it('folds long lines to 75 octets without splitting a character', () => {
    const description = 'Ñandú 🜲 '.repeat(40);

    const ics = buildIcs({ ...EVENT, description });

    const encoder = new TextEncoder();
    for (const line of ics.split('\r\n')) {
      expect(encoder.encode(line).length).toBeLessThanOrEqual(75);
    }
    expect(unfold(ics)).toContain(`DESCRIPTION:${description}`);
    expect(ics).not.toContain('�');
  });
});

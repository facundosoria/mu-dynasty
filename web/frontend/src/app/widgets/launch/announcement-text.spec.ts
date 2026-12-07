import { buildAnnouncement } from '../../../testing/factories';
import { announcementParts, announcementText } from './announcement-text';

/** 15 January, 21:00 in Argentina. */
const OPENS_AT = '2027-01-16T00:00:00Z';
const LAUNCH = buildAnnouncement();

describe('announcementText', () => {
  it('builds the notice of a confirmed opening with its date and the days left', () => {
    expect(announcementText(LAUNCH, OPENS_AT, 46, true)).toBe(
      'Gran apertura: 15 de enero, 21:00 (ARG) · faltan 46 días',
    );
  });

  it('gives no date while it is not confirmed', () => {
    expect(announcementText(LAUNCH, OPENS_AT, 46, false)).toBe('Gran apertura: fecha a confirmar');
  });

  it.each([
    [1, 'falta 1 día'],
    [0, 'es hoy'],
  ])('with %i days left says «%s»', (days, ending) => {
    expect(announcementText(LAUNCH, OPENS_AT, days, true)).toBe(
      `Gran apertura: 15 de enero, 21:00 (ARG) · ${ending}`,
    );
  });

  it.each(['info', 'maintenance', 'event'] as const)('shows the text of a %s notice', (kind) => {
    const notice = buildAnnouncement({ kind, text: 'Volvemos en un rato.' });

    expect(announcementText(notice, OPENS_AT, 3, true)).toBe('Volvemos en un rato.');
  });

  it('shows nothing for a notice that brings no text', () => {
    const notice = buildAnnouncement({ kind: 'info', text: null });

    expect(announcementText(notice, OPENS_AT, 3, true)).toBe('');
  });

  it('marks the date and the days as the parts to weigh', () => {
    const marked = announcementParts(LAUNCH, OPENS_AT, 46, true)
      .filter((part) => part.strong)
      .map((part) => part.text);

    expect(marked).toEqual(['15 de enero, 21:00 (ARG)', '46 días']);
  });
});

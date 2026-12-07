import { render, screen } from '@testing-library/angular';
import { ZonedTime } from './zoned-time';

const ARGENTINA = 'America/Argentina/Buenos_Aires';

async function show(player: string, instant: string, attributes = '') {
  const resolved = new Intl.DateTimeFormat().resolvedOptions();
  vi.spyOn(Intl.DateTimeFormat.prototype, 'resolvedOptions').mockReturnValue({
    ...resolved,
    timeZone: player,
  });
  const view = await render(
    `<mu-zoned-time instant="${instant}" timeZone="${ARGENTINA}"
      zoneLabel="hora de Argentina" ${attributes} />`,
    { imports: [ZonedTime] },
  );
  await view.fixture.whenStable();
  view.fixture.detectChanges();
  return view.container.textContent.replace(/\s+/g, ' ').trim();
}

describe('ZonedTime', () => {
  beforeAll(() => {
    const { ngServerMode } = globalThis as { ngServerMode?: boolean };
    // In server mode the local time is never added, which reads as a defect of the component.
    expect(ngServerMode, 'a test file left Angular in server mode').toBeFalsy();
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('adds the time where the player is', async () => {
    const text = await show('Europe/Madrid', '2027-01-15T21:00:00-03:00');

    expect(text).toBe('21:00 hora de Argentina · 01:00 en tu zona');
    expect(screen.getByText('21:00 hora de Argentina').getAttribute('datetime')).toBe(
      '2027-01-15T21:00:00-03:00',
    );
  });

  it('repeats the date only when it is another day there', async () => {
    const text = await show('Europe/Madrid', '2027-01-15T21:00:00-03:00', 'showDate');

    expect(text).toBe('15 de enero, 21:00 hora de Argentina · 16 de enero, 01:00 en tu zona');
  });

  it('keeps the local time short on the same day', async () => {
    const text = await show('America/Santiago', '2027-01-15T12:00:00-03:00', 'showDate');

    expect(text).toBe('15 de enero, 12:00 hora de Argentina · 12:00 en tu zona');
  });
});

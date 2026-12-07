import { toCountdownParts } from '@shared/util';
import { render, screen } from '@testing-library/angular';
import { LaunchCountdown } from './launch-countdown';
import { LaunchDate } from './launch-date';

const OPENS_AT = '2027-01-16T00:00:00Z';
const ARGENTINA = 'America/Argentina/Buenos_Aires';

async function showDate(inputs: { confirmed: boolean; timeZone?: string }) {
  const view = await render(LaunchDate, {
    inputs: { opensAt: OPENS_AT, timeZone: ARGENTINA, ...inputs },
  });
  return view.container.textContent.replace(/\s+/g, ' ');
}

describe('LaunchDate', () => {
  it('shows the day, the month and the hour of the server', async () => {
    const text = await showDate({ confirmed: true });

    expect(text).toContain('15');
    expect(text).toContain('enero 2027');
    expect(text).toContain('21:00 hora de Argentina');
    expect(text).not.toContain('a confirmar');
  });

  it('says the date is an example while it is not confirmed', async () => {
    expect(await showDate({ confirmed: false })).toContain('Fecha de ejemplo · a confirmar');
  });

  it('does not call another zone the one of Argentina', async () => {
    const text = await showDate({ confirmed: true, timeZone: 'Europe/Madrid' });

    expect(text).toContain('01:00 hora del servidor');
    expect(text).toContain('16');
  });

  it('takes its size, large unless told otherwise', async () => {
    const { fixture } = await render(LaunchDate, {
      inputs: { opensAt: OPENS_AT, timeZone: ARGENTINA, confirmed: true },
    });
    const host = fixture.nativeElement as HTMLElement;
    expect(host.getAttribute('data-size')).toBe('lg');

    fixture.componentRef.setInput('size', 'md');
    fixture.detectChanges();

    expect(host.getAttribute('data-size')).toBe('md');
  });
});

describe('LaunchCountdown', () => {
  it('is a countdown named after the opening', async () => {
    const { container } = await render(LaunchCountdown, {
      inputs: { remaining: toCountdownParts(90_000_000), size: 'md' },
    });

    expect(screen.getByRole('timer', { name: 'Falta para la apertura' })).toBeTruthy();
    expect(container.querySelector('mu-countdown')?.getAttribute('data-size')).toBe('md');
  });
});

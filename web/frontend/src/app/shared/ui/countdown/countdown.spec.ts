import { signal } from '@angular/core';
import { toCountdownParts } from '@shared/util';
import { render, screen } from '@testing-library/angular';
import { Countdown } from './countdown';

const MINUTE_MS = 60_000;
const DAY_MS = 24 * 60 * MINUTE_MS;

async function show(ms: number) {
  const remaining = signal(toCountdownParts(ms));
  const view = await render(
    '<mu-countdown [remaining]="remaining()" label="Falta para la apertura" size="lg" />',
    { imports: [Countdown], componentProperties: { remaining } },
  );
  const tick = async (next: number): Promise<void> => {
    remaining.set(toCountdownParts(next));
    view.fixture.detectChanges();
    await view.fixture.whenStable();
  };
  const spoken = (): string =>
    view.container.querySelector('[aria-live="polite"]')?.textContent.trim() ?? '';
  /** The digits at rest, cell by cell. */
  const cells = (): string[] =>
    Array.from(view.container.querySelectorAll('.cell'), (cell) =>
      Array.from(cell.querySelectorAll('.face:last-child'), (face) => face.textContent).join(''),
    );
  return { ...view, tick, spoken, cells };
}

describe('Countdown', () => {
  it('is a named timer that is not announced by itself', async () => {
    const { cells, container } = await show(46 * DAY_MS + 3 * 60 * MINUTE_MS + 5000);

    const timer = screen.getByRole('timer', { name: 'Falta para la apertura' });

    expect(timer.getAttribute('aria-live')).toBe('off');
    expect(cells()).toEqual(['46', '03', '00', '05']);
    expect(Array.from(container.querySelectorAll('.unit'), (unit) => unit.textContent)).toEqual([
      'Días',
      'Horas',
      'Minutos',
      'Segundos',
    ]);
    expect(container.querySelector('mu-countdown')?.getAttribute('data-size')).toBe('lg');
  });

  it('changes the sentence for screen readers once a minute, not once a second', async () => {
    const start = 2 * DAY_MS + 2 * MINUTE_MS + 30_000;
    const { tick, spoken, cells } = await show(start);
    const sentence = spoken();
    expect(sentence).toBe('Falta para la apertura: 2 días, 0 horas, 2 minutos');

    await tick(start - 1000);
    await tick(start - 30_000);

    expect(cells()[3]).toBe('00');
    expect(spoken()).toBe(sentence);

    await tick(start - 31_000);

    expect(spoken()).toBe('Falta para la apertura: 2 días, 0 horas, 1 minuto');
  });

  it('uses the singular for one of each', async () => {
    const { spoken } = await show(DAY_MS + 60 * MINUTE_MS + MINUTE_MS);

    expect(spoken()).toBe('Falta para la apertura: 1 día, 1 hora, 1 minuto');
  });

  it('grows beyond two digits', async () => {
    const { cells, tick } = await show(100 * DAY_MS);
    expect(cells()[0]).toBe('100');

    await tick(100 * DAY_MS - 1000);

    expect(cells()).toEqual(['99', '23', '59', '59']);
  });
});

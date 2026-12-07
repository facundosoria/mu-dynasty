import { signal } from '@angular/core';
import { LaunchStore } from '@data-access/launch';
import { screen } from '@testing-library/angular';
import { buildGameEvent, buildNextEvent } from '../../../../../testing/factories';
import { renderBlock } from '../home-block.testing';
import { HomeNextEvent } from './home-next-event';

const NEXT = '/api/events/next';
const MINUTE_MS = 60_000;
const event = buildGameEvent();
const STARTS = Date.parse(String(event.nextStartsAt));
const ENDS = STARTS + Number(event.durationMinutes) * MINUTE_MS;

async function show() {
  const now = signal(STARTS - MINUTE_MS);
  const view = await renderBlock(HomeNextEvent, [{ provide: LaunchStore, useValue: { now } }]);
  return { now, ...view };
}

const title = () => screen.queryByRole('heading', { level: 2, name: 'Próximo evento' });

describe('HomeNextEvent', () => {
  it('shows the next event with the way to every schedule', async () => {
    const { answer } = await show();

    await answer(NEXT, buildNextEvent({ event }));

    expect(title()).toBeTruthy();
    expect(screen.getByText(event.name)).toBeTruthy();
    expect(screen.getByRole('timer', { name: `Falta para ${event.name}` })).toBeTruthy();
    const all = screen.getByRole('link', { name: 'Ver todos los horarios' });
    expect(all.getAttribute('href')).toBe('/informacion#eventos');
  });

  it('keeps the room of the strip while the event is on its way', async () => {
    const { container } = await show();

    expect(container.querySelector('.strip-skeleton')).toBeTruthy();
  });

  it('leaves the whole block out without an event', async () => {
    const { answer, container, warn } = await show();

    await answer(NEXT, buildNextEvent({ event: null }));

    expect(container.querySelector('section')).toBeNull();
    expect(warn).not.toHaveBeenCalled();
  });

  it('leaves the whole block out when it cannot be asked, and writes it down', async () => {
    const { fail, container, warn } = await show();

    await fail(NEXT);

    expect(container.querySelector('section')).toBeNull();
    expect(warn).toHaveBeenCalledOnce();
  });

  it('asks once for the following event when the one on screen ends', async () => {
    const { answer, http, now, settle } = await show();
    await answer(NEXT, buildNextEvent({ event }));

    now.set(ENDS - 1);
    await settle();
    http.expectNone((request) => request.url === NEXT);
    now.set(ENDS);
    await settle();
    // The answer is still the same event: it is not asked a second time.
    await answer(NEXT, buildNextEvent({ event }));
    now.set(ENDS + MINUTE_MS);
    await settle();

    http.expectNone((request) => request.url === NEXT);
  });
});

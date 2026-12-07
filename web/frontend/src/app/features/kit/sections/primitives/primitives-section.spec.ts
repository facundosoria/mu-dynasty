import { provideRouter } from '@angular/router';
import { ICONS } from '@shared/ui';
import { fireEvent, render, screen, within } from '@testing-library/angular';
import { PrimitivesSection } from './primitives-section';

async function show() {
  const view = await render(PrimitivesSection, { providers: [provideRouter([])] });
  const demo = (name: string): HTMLElement => {
    const found = view.container.querySelector<HTMLElement>(`#demo-${name}`);
    if (!found) throw new Error(`There is no demo ${name}`);
    return found;
  };
  const press = (name: string, inside: string): void => {
    fireEvent.click(within(demo(inside)).getByRole('button', { name }));
    view.fixture.detectChanges();
  };
  return { ...view, demo, press };
}

describe('PrimitivesSection', () => {
  it('shows every icon', async () => {
    const { demo } = await show();

    expect(within(demo('icons')).getAllByRole('listitem')).toHaveLength(Object.keys(ICONS).length);
  });

  it('counts the clicks of the buttons', async () => {
    const { demo, press } = await show();

    press('Ancho completo', 'buttons');

    expect(demo('buttons').textContent).toContain('Clics: 1');
  });

  it('moves the countdowns on by a second', async () => {
    const { demo, press } = await show();
    const seconds = (): string =>
      Array.from(demo('countdown').querySelectorAll('.cell:last-child .face:last-child'))
        .map((face) => face.textContent)
        .join('');
    const before = seconds();

    press('Avanzar un segundo', 'countdown');

    expect(seconds()).not.toBe(before);
  });

  it.each([
    ['loading', 'async', '.piece'],
    ['empty', 'async', 'mu-empty-state'],
    ['error', 'async', 'mu-error-state'],
    ['offline', 'async', 'mu-error-state.is-offline'],
    ['refreshing', 'async', 'mu-panel'],
  ])('shows the %s state of the view', async (status, name, expected) => {
    const { demo, press } = await show();

    press(status, name);

    expect(demo(name).querySelector(`mu-async-view ${expected}`)).not.toBeNull();
  });

  it('goes back to loading on a retry', async () => {
    const { demo, press } = await show();
    press('error', 'async');

    press('Reintentar', 'async');

    expect(demo('async').querySelector('mu-skeleton')).not.toBeNull();
  });

  it('tells where a hovered link leads', async () => {
    const { demo, fixture } = await show();

    fireEvent.pointerEnter(screen.getByRole('link', { name: 'Descargar cliente' }));
    fixture.detectChanges();

    expect(demo('design-buttons').textContent).toContain('/descargas');
  });
});

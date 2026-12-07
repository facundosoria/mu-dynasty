import { render, screen } from '@testing-library/angular';
import { DialogSpecimen } from './dialog-specimen';
import { PartsDemo } from './parts-demo';
import { Specimen } from './specimen';
import { ToastSpecimen } from './toast-specimen';

async function setup(template: string) {
  const view = await render(template, { imports: [Specimen] });
  await view.fixture.whenStable();
  return view;
}

describe('Specimen', () => {
  it.each([
    ['normal', 'Normal'],
    ['disabled', 'Deshabilitado'],
    ['error', 'Con error'],
    ['value', 'Con valor'],
  ])('captions the %s state and forces nothing', async (state, caption) => {
    await setup(
      `<mu-specimen state="${state}" target="button"><button i18n>Ver</button></mu-specimen>`,
    );

    expect(screen.getByText(caption)).toBeTruthy();
    expect(screen.getByRole('button').hasAttribute('data-force')).toBe(false);
  });

  it.each(['hover', 'focus'])('forces the %s state on the chosen element', async (state) => {
    const { container } = await setup(
      `<mu-specimen state="${state}" target="button" detail="botón">
         <button i18n>Ver</button>
       </mu-specimen>`,
    );

    expect(screen.getByRole('button').getAttribute('data-force')).toBe(state);
    expect(container.querySelector('mu-specimen')?.getAttribute('data-state')).toBe(state);
    expect(screen.getByText(/· botón$/)).toBeTruthy();
  });

  it('forces another state when asked to', async () => {
    await setup(
      `<mu-specimen state="value" target="button" force="current">
         <button i18n>Ver</button>
       </mu-specimen>`,
    );

    expect(screen.getByRole('button').getAttribute('data-force')).toBe('current');
  });

  it('leaves alone a specimen without a matching element', async () => {
    const { container } = await setup(
      `<mu-specimen state="hover"></mu-specimen><mu-specimen state="focus" target="a" />`,
    );

    expect(container.querySelector('[data-force]')).toBeNull();
  });
});

describe('still overlays', () => {
  it('draws the sample dialog in place', async () => {
    const { container } = await render(DialogSpecimen);

    expect(screen.queryByRole('dialog')).toBeNull();
    expect(screen.getByRole('button', { name: 'Aceptar' })).toBeTruthy();
    expect(container.querySelector('.mu-modal-surface')).toBeTruthy();
    screen.getByRole('button', { name: 'Cancelar' }).click();
  });

  it('keeps a toast on screen', async () => {
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] });
    try {
      const { fixture } = await render(ToastSpecimen, { inputs: { message: 'Quieto' } });
      vi.advanceTimersByTime(60_000);
      fixture.detectChanges();

      expect(screen.getByText('Quieto')).toBeTruthy();
    } finally {
      vi.useRealTimers();
    }
  });

  it('shows a specimen for each of the other controls', async () => {
    const { container, fixture } = await render(PartsDemo);
    await fixture.whenStable();
    const controls = [...container.querySelectorAll('[data-control]')];

    expect(controls.map((control) => control.getAttribute('data-control'))).toEqual([
      'tabs',
      'disclosure',
      'toc',
      'table',
      'pagination',
      'load-more',
      'breadcrumbs',
      'copy-button',
      'back-to-top',
      'dialog',
      'drawer',
      'toast',
    ]);
  });
});

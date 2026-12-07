import { provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { dropStyleSheets, fakeStores } from '../stores.testing';
import { BottomBar } from './bottom-bar';

async function show(world: Parameters<typeof fakeStores>[0] = {}) {
  const view = await render(
    `<mu-bottom-bar />
     <input aria-label="Usuario" />
     <textarea aria-label="Mensaje"></textarea>
     <input type="checkbox" aria-label="Acepto" />`,
    { imports: [BottomBar], providers: [provideRouter([]), ...fakeStores(world).providers] },
  );
  dropStyleSheets(view.container.ownerDocument);
  const hidden = (): boolean => {
    view.fixture.detectChanges();
    return view.container.querySelector('mu-bottom-bar')?.classList.contains('is-hidden') ?? false;
  };
  return { ...view, hidden };
}

describe('BottomBar', () => {
  it('keeps download, Discord and WhatsApp at hand', async () => {
    await show();

    expect(screen.getByRole('link', { name: 'Descargar' }).getAttribute('href')).toBe('/descargas');
    expect(screen.getByRole('link', { name: /^Discord/ })).toBeTruthy();
    expect(screen.getByRole('link', { name: /^WhatsApp: seguir el canal/ })).toBeTruthy();
  });

  it('offers the download alone while the community links are missing', async () => {
    await show({ community: null });

    expect(screen.getAllByRole('link').map((link) => link.textContent.trim())).toEqual([
      'Descargar',
    ]);
  });

  it.each(['Usuario', 'Mensaje'])('steps aside while the player types in «%s»', async (name) => {
    const { hidden } = await show();
    const field = screen.getByRole('textbox', { name });

    fireEvent.focusIn(field);
    expect(hidden()).toBe(true);

    fireEvent.focusOut(field, { relatedTarget: null });
    expect(hidden()).toBe(false);
  });

  it('comes back only after the press that took the focus out of the field', async () => {
    const { hidden } = await show();
    const field = screen.getByRole('textbox', { name: 'Usuario' });
    const page = field.ownerDocument;

    for (const end of ['pointerUp', 'pointerCancel'] as const) {
      fireEvent.focusIn(field);
      fireEvent.pointerDown(page.body);
      fireEvent.focusOut(field, { relatedTarget: null });
      expect(hidden()).toBe(true);

      fireEvent[end](page.body);
      expect(hidden()).toBe(false);
    }
  });

  it('does not move for a press while nobody types', async () => {
    const { hidden } = await show();

    fireEvent.pointerDown(screen.getByRole('checkbox', { name: 'Acepto' }));

    expect(hidden()).toBe(false);
  });

  it('stays for a control that brings up no keyboard', async () => {
    const { hidden } = await show();

    fireEvent.focusIn(screen.getByRole('checkbox', { name: 'Acepto' }));

    expect(hidden()).toBe(false);
  });

  it('stays hidden when the focus goes from one field to the next', async () => {
    const { hidden } = await show();
    const first = screen.getByRole('textbox', { name: 'Usuario' });
    const next = screen.getByRole('textbox', { name: 'Mensaje' });

    fireEvent.focusIn(first);
    fireEvent.focusOut(first, { relatedTarget: next });

    expect(hidden()).toBe(true);
  });
});

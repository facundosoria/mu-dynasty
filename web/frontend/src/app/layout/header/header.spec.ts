import { Component } from '@angular/core';
import { DeferBlockBehavior } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SEARCH_LAUNCHER } from '@core';
import { fireEvent, render, screen, waitFor, within } from '@testing-library/angular';
import { dropStyleSheets, fakeStores } from '../stores.testing';
import { Header } from './header';

@Component({ template: '' })
class Page {}

async function show(path: string) {
  const open = vi.fn();
  const view = await render(Header, {
    // The drawer is deferred until it is first asked for.
    deferBlockBehavior: DeferBlockBehavior.Playthrough,
    providers: [
      provideRouter([{ path: '**', component: Page }]),
      { provide: SEARCH_LAUNCHER, useValue: { open } },
      ...fakeStores().providers,
    ],
  });
  await view.navigate(path);
  view.fixture.detectChanges();
  dropStyleSheets(view.container.ownerDocument);
  const settle = async (): Promise<void> => {
    view.fixture.detectChanges();
    await view.fixture.whenStable();
  };
  const toggle = screen.getByRole('button', { name: 'Menú' });
  const openMenu = async (): Promise<HTMLElement> => {
    // A click alone, without focusing first, which is how Safari clicks.
    fireEvent.click(toggle);
    await settle();
    return await screen.findByRole('dialog', { name: 'Menú' });
  };
  const logos = (): (string | null)[] =>
    Array.from(view.container.querySelectorAll('mu-logo'), (logo) =>
      logo.getAttribute('data-variant'),
    );
  return { ...view, open, toggle, openMenu, settle, logos };
}

describe('Header', () => {
  // jsdom has no layout, so the CDK would find nothing visible to focus.
  beforeEach(() => {
    const boxes = [new DOMRect(0, 0, 1, 1)] as unknown as DOMRectList;
    vi.spyOn(HTMLElement.prototype, 'getClientRects').mockReturnValue(boxes);
  });
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('offers the six pages of the menu and marks the current one', async () => {
    await show('/ranking');
    const menu = screen.getByRole('navigation', { name: 'Principal' });

    const links = within(menu).getAllByRole('link');
    expect(links.map((link) => link.textContent.trim())).toEqual([
      'Inicio',
      'Información',
      'Noticias',
      'Ranking',
      'Wiki',
      'Descargas',
    ]);
    const current = links.filter((link) => link.getAttribute('aria-current') === 'page');
    expect(current.map((link) => link.getAttribute('href'))).toEqual(['/ranking']);
  });

  it('keeps a section marked inside it, and the home page only at home', async () => {
    await show('/wiki/sets');

    const menu = screen.getByRole('navigation', { name: 'Principal' });
    expect(within(menu).getByRole('link', { name: 'Wiki' }).getAttribute('aria-current')).toBe(
      'page',
    );
    expect(within(menu).getByRole('link', { name: 'Inicio' }).getAttribute('aria-current')).toBe(
      null,
    );
  });

  it('leads home and to the account', async () => {
    await show('/acceder');

    const home = screen.getByRole('link', { name: 'MU Dynasty · Reforge, inicio' });
    expect(home.getAttribute('href')).toBe('/');
    expect(screen.getByRole('link', { name: 'Acceder' }).getAttribute('aria-current')).toBe('page');
    expect(screen.getByRole('link', { name: 'Crear cuenta' }).getAttribute('href')).toBe(
      '/registro',
    );
  });

  it('carries only the emblem on the home page', async () => {
    const { logos } = await show('/');

    expect(logos()).toEqual(['emblem']);
  });

  it('carries the horizontal logo elsewhere, with the emblem for narrow screens', async () => {
    const { logos } = await show('/noticias');

    expect(logos()).toEqual(['emblem', 'horizontal']);
  });

  it('opens the search', async () => {
    const { open } = await show('/');

    fireEvent.click(screen.getByRole('button', { name: 'Buscar' }));

    expect(open).toHaveBeenCalledWith();
  });

  it('focuses the button of the search first, so the palette can give the focus back', async () => {
    const { open } = await show('/');
    const button = screen.getByRole('button', { name: 'Buscar' });
    let focused: Element | null = null;
    open.mockImplementation(() => (focused = button.ownerDocument.activeElement));

    // A click alone, without focusing first, which is how Safari clicks.
    fireEvent.click(button);

    expect(focused).toBe(button);
  });

  it('on narrow screens opens the whole menu in a drawer', async () => {
    const { toggle, openMenu } = await show('/ranking');
    expect(toggle.getAttribute('aria-expanded')).toBe('false');

    const drawer = await openMenu();

    expect(toggle.getAttribute('aria-expanded')).toBe('true');
    expect(drawer.querySelector(`#${String(toggle.getAttribute('aria-controls'))}`)).toBeTruthy();
    const names = within(drawer)
      .getAllByRole('link')
      .map((link) => link.getAttribute('aria-label') ?? link.textContent.trim());
    expect(names).toEqual([
      'Inicio',
      'Información',
      'Noticias',
      'Ranking',
      'Wiki',
      'Descargas',
      'Acceder',
      'Discord (se abre en otra pestaña)',
      'Seguir el canal de WhatsApp (se abre en otra pestaña)',
    ]);
    expect(within(drawer).getByRole('link', { name: 'Ranking' }).getAttribute('aria-current')).toBe(
      'page',
    );
  });

  it.each([
    ['another page', 'Noticias'],
    ['the page already on screen', 'Ranking'],
  ])('closes the drawer on the way to %s', async (_case, name) => {
    const { toggle, openMenu, settle } = await show('/ranking');
    const drawer = await openMenu();

    fireEvent.click(within(drawer).getByRole('link', { name }));
    await settle();

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).toBeNull();
    });
    expect(toggle.getAttribute('aria-expanded')).toBe('false');
  });

  it('gives the focus back to the button of the menu when the drawer closes', async () => {
    const { toggle, openMenu, settle } = await show('/ranking');
    const drawer = await openMenu();

    fireEvent.click(within(drawer).getByRole('button', { name: 'Cerrar' }));
    await settle();

    await waitFor(() => {
      expect(toggle.ownerDocument.activeElement).toBe(toggle);
    });
  });

  it('closes the drawer when the player goes somewhere by other means', async () => {
    const { openMenu, navigate, settle } = await show('/ranking');
    await openMenu();

    await navigate('/wiki');
    await settle();

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).toBeNull();
    });
  });

  it('closes the drawer before opening the search from it', async () => {
    const { open, openMenu, settle } = await show('/ranking');
    const drawer = await openMenu();

    fireEvent.click(within(drawer).getByRole('button', { name: 'Buscar' }));
    await settle();

    await waitFor(() => {
      expect(screen.queryByRole('dialog')).toBeNull();
    });
    expect(open).toHaveBeenCalledWith();
  });
});

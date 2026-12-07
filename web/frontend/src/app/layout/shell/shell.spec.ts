import { LiveAnnouncer } from '@angular/cdk/a11y';
import { ViewportScroller } from '@angular/common';
import { Component } from '@angular/core';
import { DeferBlockBehavior, TestBed } from '@angular/core/testing';
import { Title } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { ToastService } from '@shared/ui/toast/toast.service';
import { fireEvent, render, screen } from '@testing-library/angular';
import { dropStyleSheets, fakeStores } from '../stores.testing';
import { Shell } from './shell';

@Component({ template: '<h1 i18n>Una página</h1><button type="button" i18n>Algo</button>' })
class Page {}

@Component({ template: '<p i18n>Sin título</p>' })
class Bare {}

async function show() {
  const announce = vi.fn(() => Promise.resolve());
  const view = await render(Shell, {
    // The footer and the toast outlet are deferred.
    deferBlockBehavior: DeferBlockBehavior.Playthrough,
    providers: [
      provideRouter([
        { path: 'ranking', component: Page },
        { path: 'noticias', component: Page },
        { path: 'vacia', component: Bare },
      ]),
      ...fakeStores({ announcement: null, community: null, tagline: null }).providers,
      { provide: LiveAnnouncer, useValue: { announce } },
    ],
  });
  const go = async (path: string): Promise<void> => {
    await view.navigate(path);
    view.fixture.detectChanges();
    await view.fixture.whenStable();
  };
  const page = view.container.ownerDocument;
  return { ...view, go, announce, page };
}

describe('Shell', () => {
  it('frames the page before any data arrives', async () => {
    const { go, container } = await show();
    await go('/ranking');
    dropStyleSheets(container.ownerDocument);

    expect(screen.getByRole('banner')).toBeTruthy();
    expect(screen.getByRole('main').textContent).toContain('Una página');
    expect(screen.getByRole('contentinfo')).toBeTruthy();
    expect(screen.getByRole('navigation', { name: 'Barra de accesos' })).toBeTruthy();
    expect(screen.queryByRole('complementary')).toBeNull();
    expect(container.querySelectorAll('mu-toast-outlet')).toHaveLength(0);
    expect(container.querySelectorAll('mu-back-to-top')).toHaveLength(1);
  });

  it('marks the place of the toasts before any, for a modal to leave it usable', async () => {
    const { go, container } = await show();
    await go('/ranking');

    expect(container.querySelectorAll('[data-mu-above-modal]')).toHaveLength(1);
  });

  it('mounts one toast outlet, with the first toast', async () => {
    const { go, container, fixture } = await show();
    await go('/ranking');
    const toasts = TestBed.inject(ToastService);

    toasts.show('Uno');
    toasts.show('Dos');

    await vi.waitFor(async () => {
      fixture.detectChanges();
      await fixture.whenStable();
      expect(container.querySelectorAll('mu-toast-outlet')).toHaveLength(1);
    });
  });

  it('links to the content of the current page and moves the focus there', async () => {
    const { go, page } = await show();
    await go('/ranking?pagina=2');
    const skip = screen.getByRole('link', { name: 'Saltar al contenido' });

    expect(page.querySelector('a[href], button')).toBe(skip);
    expect(skip.getAttribute('href')).toBe('/ranking?pagina=2#contenido');
    const followed = fireEvent.click(skip);

    expect(followed).toBe(false);
    expect(page.activeElement).toBe(screen.getByRole('main'));
  });

  it('leaves the focus alone on the first page', async () => {
    const { go, page, announce } = await show();

    await go('/ranking');

    expect(page.activeElement).toBe(page.body);
    expect(announce).not.toHaveBeenCalled();
  });

  it('moves the focus to the heading of the next page and says its title', async () => {
    const { go, page, announce } = await show();
    await go('/ranking');
    TestBed.inject(Title).setTitle('Noticias · MU Dynasty');

    await go('/noticias');

    const heading = screen.getByRole('heading', { level: 1 });
    expect(page.activeElement).toBe(heading);
    expect(heading.getAttribute('tabindex')).toBe('-1');
    await vi.waitFor(() => {
      expect(announce).toHaveBeenCalledExactlyOnceWith('Noticias · MU Dynasty');
    });
  });

  it('moves the focus to the content of a page without a heading', async () => {
    const { go, page } = await show();
    await go('/ranking');

    await go('/vacia');

    expect(page.activeElement).toBe(screen.getByRole('main'));
  });

  it('leaves the focus alone when only the filters of the page change', async () => {
    const { go, page, announce } = await show();
    await go('/ranking');
    const button = screen.getByRole('button', { name: 'Algo' });
    button.focus();

    await go('/ranking?clase=elf');

    expect(page.activeElement).toBe(button);
    expect(announce).not.toHaveBeenCalled();
  });

  it('keeps a link to a part of a page clear of the header', async () => {
    const setOffset = vi.fn<(offset: () => [number, number]) => void>();
    await render(Shell, {
      providers: [
        provideRouter([]),
        ...fakeStores().providers,
        { provide: ViewportScroller, useValue: { setOffset } },
      ],
    });
    const header = screen.getByRole('banner').closest('mu-header');
    vi.spyOn(header as HTMLElement, 'clientHeight', 'get').mockReturnValue(77);

    expect(setOffset.mock.calls[0]?.[0]()).toEqual([0, 77]);
  });
});

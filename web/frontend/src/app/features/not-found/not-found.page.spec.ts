import { provideRouter } from '@angular/router';
import { Meta } from '@angular/platform-browser';
import { TestBed } from '@angular/core/testing';
import { APP_ENV, SEARCH_LAUNCHER } from '@core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { NotFoundPage } from './not-found.page';

async function show() {
  const open = vi.fn();
  const view = await render(NotFoundPage, {
    providers: [
      provideRouter([]),
      { provide: APP_ENV, useValue: { siteOrigin: 'http://localhost' } },
      { provide: SEARCH_LAUNCHER, useValue: { open } },
    ],
  });
  const settle = async (): Promise<void> => {
    view.fixture.detectChanges();
    await view.fixture.whenStable();
  };
  return { ...view, open, settle };
}

describe('NotFoundPage', () => {
  it('says the page is lost and offers three ways on', async () => {
    await show();

    expect(
      screen.getByRole('heading', { level: 1, name: 'Esta página se perdió en la niebla' }),
    ).toBeTruthy();
    expect(screen.getAllByRole('link').map((link) => link.getAttribute('href'))).toEqual([
      '/',
      '/wiki',
      '/descargas',
    ]);
  });

  it('asks not to be indexed', async () => {
    await show();

    expect(TestBed.inject(Meta).getTag('name="robots"')?.content).toBe('noindex');
  });

  it('opens the search with what was typed, when asked to', async () => {
    const { settle, open } = await show();
    const field = screen.getByRole('searchbox', { name: 'Buscar en el sitio' });
    const send = (query: string): void => {
      fireEvent.input(field, { target: { value: query } });
      fireEvent.keyDown(field, { key: 'Enter' });
    };

    send('   ');
    send(' ancient ');
    await settle();
    expect(open).toHaveBeenCalledExactlyOnceWith('ancient');

    fireEvent.click(screen.getByRole('button', { name: 'Buscar' }));
    await settle();
    expect(open).toHaveBeenCalledTimes(2);
  });

  it('waits to be asked: typing alone opens nothing', async () => {
    vi.useFakeTimers();
    const { open } = await show();

    fireEvent.input(screen.getByRole('searchbox', { name: 'Buscar en el sitio' }), {
      target: { value: 'dragon' },
    });
    await vi.advanceTimersByTimeAsync(1000);

    expect(open).not.toHaveBeenCalled();
    vi.useRealTimers();
  });
});

import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { StorageService } from '@core';
import { DIALOG_DATA, DialogRef } from '@shared/ui';
import { fireEvent, render, screen } from '@testing-library/angular';
import { SearchIndexService } from './search-index.service';
import { SearchPalette } from './search-palette';
import { SEARCH_DELAY_MS } from './search.store';
import { fakeIndex } from './search.testing';

async function show(initialQuery = '', load?: () => Promise<void>) {
  const close = vi.fn();
  const view = await render(SearchPalette, {
    providers: [
      provideRouter([]),
      { provide: DialogRef, useValue: { close } },
      { provide: DIALOG_DATA, useValue: { initialQuery } },
      { provide: StorageService, useValue: { get: () => [], set: vi.fn() } },
      { provide: SearchIndexService, useValue: fakeIndex(load) },
    ],
  });
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  const settle = async (): Promise<void> => {
    await vi.advanceTimersByTimeAsync(SEARCH_DELAY_MS);
    view.fixture.detectChanges();
  };
  await settle();
  const field = screen.getByRole<HTMLInputElement>('combobox', { name: 'Buscar en el sitio' });
  const type = async (query: string): Promise<void> => {
    fireEvent.input(field, { target: { value: query } });
    await settle();
  };
  const press = async (key: string): Promise<void> => {
    fireEvent.keyDown(field, { key });
    await settle();
  };
  const active = (): string | undefined =>
    screen
      .queryAllByRole('option')
      .find((option) => option.getAttribute('aria-selected') === 'true')?.id;
  return { ...view, field, type, press, active, close, navigate, settle };
}

describe('SearchPalette', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    // jsdom does not lay anything out, so it has nothing to scroll.
    Element.prototype.scrollIntoView = vi.fn();
  });
  afterEach(() => {
    vi.useRealTimers();
  });

  it('is a combobox that controls its list and points at the active option', async () => {
    const { field, active } = await show();
    const list = screen.getByRole('listbox', { name: 'Resultados' });

    expect(field.getAttribute('aria-expanded')).toBe('true');
    expect(field.getAttribute('aria-controls')).toBe(list.id);
    expect(field.getAttribute('aria-autocomplete')).toBe('list');
    expect(field.getAttribute('aria-activedescendant')).toBe(active());
    expect(screen.getByRole('group', { name: 'Accesos rápidos' })).toBeTruthy();
    expect(screen.getAllByRole('option')).toHaveLength(4);
  });

  it('groups the results under their titles, marks the match and announces the count', async () => {
    const { type } = await show();

    await type('dragn armr');

    const group = screen.getByRole('group', { name: 'Items' });
    const [first] = screen.getAllByRole('option');
    expect(group.contains(first ?? null)).toBe(true);
    expect(first?.querySelector('.search-palette__title')?.textContent).toBe('Dragon Armor');
    expect([...(first?.querySelectorAll('mark') ?? [])].map((mark) => mark.textContent)).toEqual([
      'Dragon',
      'Armor',
    ]);
    expect(screen.getByRole('status').textContent).toBe('2 resultados');
  });

  it('shows the icon of an item, and the icon of its kind for the rest', async () => {
    const { type } = await show();

    await type('dragon armor');
    const [item] = screen.getAllByRole('option');
    expect(item?.querySelector('mu-item-icon img')?.getAttribute('src')).toBe(
      '/img/items/item_8_1_0.png',
    );
    expect(item?.querySelector('mu-item-icon img')?.getAttribute('alt')).toBe('');

    await type('warrior');
    const [set] = screen.getAllByRole('option');
    expect(set?.querySelector('mu-item-icon')).toBeNull();
    expect(set?.querySelector('mu-icon')).toBeTruthy();
  });

  it('is worked with the keys while the focus stays in the field', async () => {
    const { field, press, active } = await show();
    const ids = screen.getAllByRole('option').map((option) => option.id);

    await press('ArrowDown');
    expect(active()).toBe(ids[1]);
    expect(field.getAttribute('aria-activedescendant')).toBe(ids[1]);
    await press('ArrowUp');
    await press('ArrowUp');
    expect(active()).toBe(ids[3]);
    await press('Home');
    expect(active()).toBe(ids[0]);
    await press('End');
    expect(active()).toBe(ids[3]);
    await press('a');
    expect(active()).toBe(ids[3]);
  });

  it('closes and goes to the chosen result with Enter', async () => {
    const { type, press, close, navigate } = await show();
    await type('warrior');
    expect(screen.getByRole('status').textContent).toBe('1 resultado');

    await press('Enter');

    expect(close).toHaveBeenCalledOnce();
    expect(navigate).toHaveBeenCalledExactlyOnceWith('/ancient/warrior');
  });

  it('goes to the result that is clicked, and follows the pointer', async () => {
    const { navigate, active, settle } = await show();
    const ranking = screen.getByRole('option', { name: /Ranking/ });

    fireEvent.pointerMove(ranking);
    await settle();
    expect(active()).toBe(ranking.id);
    fireEvent.click(ranking);

    expect(navigate).toHaveBeenCalledExactlyOnceWith('/ranking');
  });

  it('says it found nothing, naming what was typed', async () => {
    const { type } = await show();

    await type('zzzzz');

    expect(screen.getByText('No encontramos nada para “zzzzz”')).toBeTruthy();
    expect(screen.getByRole('group', { name: 'Accesos rápidos' })).toBeTruthy();
    expect(screen.getByRole('status').textContent).toBe('0 resultados');
  });

  it('starts with the query it is opened with', async () => {
    const { field } = await show('warrior');

    expect(field.value).toBe('warrior');
    expect(screen.getByRole('option', { name: /Warrior/ })).toBeTruthy();
  });

  it('has no expanded list while the index is on its way', async () => {
    const never = () => new Promise<void>(() => undefined);
    const { field, type, press, navigate, container } = await show('', never);

    await type('warrior');

    expect(container.querySelectorAll('mu-skeleton')).toHaveLength(3);
    expect(field.getAttribute('aria-expanded')).toBe('false');
    expect(field.hasAttribute('aria-controls')).toBe(false);
    expect(field.hasAttribute('aria-activedescendant')).toBe(false);
    await press('Enter');
    expect(navigate).not.toHaveBeenCalled();
  });

  it('offers to try again when the index does not arrive', async () => {
    const load = vi.fn(() => Promise.resolve()).mockRejectedValueOnce(new SyntaxError('bad'));
    const { settle } = await show('', load);

    fireEvent.click(screen.getByRole('button', { name: 'Reintentar' }));
    await settle();

    expect(load).toHaveBeenCalledTimes(2);
    expect(screen.queryByRole('alert')).toBeNull();
  });

  it('can be closed with its button', async () => {
    const { close } = await show();

    fireEvent.click(screen.getByRole('button', { name: 'Cerrar la búsqueda' }));

    expect(close).toHaveBeenCalledOnce();
  });
});

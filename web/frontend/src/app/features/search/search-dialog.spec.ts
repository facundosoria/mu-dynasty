import { ErrorHandler, Injector } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor } from '@testing-library/angular';
import { openSearch } from './open-search';
import { SearchDialog } from './search-dialog';
import { SearchIndexService } from './search-index.service';
import { fakeIndex } from './search.testing';

async function setup() {
  const view = await render('<button type="button">Abrir</button>', {
    providers: [provideRouter([]), { provide: SearchIndexService, useValue: fakeIndex() }],
  });
  return { ...view, injector: TestBed.inject(Injector) };
}

describe('openSearch', () => {
  beforeEach(() => {
    Element.prototype.scrollIntoView = vi.fn();
  });

  it('opens one palette, with the query, and another once it was closed', async () => {
    const { injector, fixture } = await setup();

    openSearch(injector, 'dragon');
    openSearch(injector);
    const field = await screen.findByRole<HTMLInputElement>('combobox');
    await fixture.whenStable();

    expect(screen.getAllByRole('dialog', { name: 'Buscar en el sitio' })).toHaveLength(1);
    expect(field.value).toBe('dragon');

    screen.getByRole('button', { name: 'Cerrar la búsqueda' }).click();
    await waitFor(() => {
      expect(screen.queryByRole('dialog')).toBeNull();
    });
    TestBed.inject(SearchDialog).open();

    expect((await screen.findByRole<HTMLInputElement>('combobox')).value).toBe('');
  });

  it('reports a palette that could not be opened', async () => {
    const handleError = vi.fn();
    const broken = {
      get: (token: unknown) => {
        if (token === ErrorHandler) return { handleError };
        throw new Error('no palette');
      },
    } as unknown as Injector;

    openSearch(broken);

    await waitFor(() => {
      expect(handleError).toHaveBeenCalledOnce();
    });
  });
});

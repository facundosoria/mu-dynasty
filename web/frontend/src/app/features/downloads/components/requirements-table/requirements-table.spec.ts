import { signal } from '@angular/core';
import { ViewportService } from '@core';
import { render, screen, within } from '@testing-library/angular';
import { buildDownloads } from '../../../../../testing/factories';
import { RequirementsTable } from './requirements-table';

const LABELS = ['Sistema operativo', 'Procesador', 'Memoria', 'Placa de video', 'Espacio en disco'];

const show = (wide: boolean) =>
  render(RequirementsTable, {
    inputs: { requirements: buildDownloads().requirements },
    providers: [{ provide: ViewportService, useValue: { atLeast: () => signal(wide) } }],
  });

const texts = (elements: HTMLElement[]): string[] =>
  elements.map((each) => each.textContent.trim());

describe('RequirementsTable', () => {
  it('sets the minimum and the recommended side by side where there is room', async () => {
    await show(true);
    const table = within(screen.getByRole('table', { name: 'Requisitos del sistema' }));

    expect(screen.getByRole('heading', { level: 2, name: 'Requisitos' })).toBeTruthy();
    expect(texts(table.getAllByRole('columnheader'))).toEqual(['Mínimos', 'Recomendados']);
    expect(texts(table.getAllByRole('rowheader'))).toEqual(LABELS);
    expect(table.getByRole('row', { name: 'Memoria 4 GB 8 GB' })).toBeTruthy();
  });

  it('turns into a list on a phone', async () => {
    await show(false);

    expect(screen.queryByRole('table')).toBeNull();
    const rows = screen.getAllByRole('listitem');
    expect(rows).toHaveLength(LABELS.length);
    expect(rows[2]?.textContent).toMatch(/Memoria\s*Mínimos: 4 GB\s*Recomendados: 8 GB/);
  });
});

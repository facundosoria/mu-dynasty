import type { DownloadFile } from '@data-access/models';
import { COPY_HANDLER } from '@shared/ui';
import { fireEvent, render, screen } from '@testing-library/angular';
import { buildDownloadFile } from '../../../../../testing/factories';
import { DownloadCard } from './download-card';

const SUM = 'a'.repeat(32) + 'b'.repeat(32);

async function show(file: Partial<DownloadFile> = {}, inputs: Record<string, boolean> = {}) {
  const write = vi.fn(() => Promise.resolve(true));
  const view = await render(DownloadCard, {
    inputs: { file: buildDownloadFile({ sha256: SUM, ...file }), ...inputs },
    providers: [{ provide: COPY_HANDLER, useValue: write }],
  });
  return { ...view, write };
}

const download = (name: string): HTMLElement =>
  screen.getByRole('link', { name: `${name} (se abre en otra pestaña)` });

describe('DownloadCard', () => {
  it('says what the file is, when it came out, its size and where it is hosted', async () => {
    const { container } = await show();
    const text = container.textContent.replace(/\s+/g, ' ');

    expect(screen.getByRole('heading', { level: 2, name: 'Cliente completo' })).toBeTruthy();
    expect(text).toContain('Versión 1.0.0');
    expect(text).toContain('Publicado el 10 de enero de 2027 · 1,8 GB · alojado en MEGA');
  });

  it('leads out to the host with the one filled button when it is the main action', async () => {
    await show({}, { primary: true });
    const link = download('Descargar cliente completo');

    expect(link.getAttribute('href')).toBe('https://mega.nz/file/ejemplo');
    expect(link.getAttribute('target')).toBe('_blank');
    expect(link.getAttribute('rel')).toBe('noopener noreferrer');
    expect(link.getAttribute('data-variant')).toBe('primary');
    expect(link.getAttribute('data-size')).toBe('lg');
  });

  it.each([
    ['patch', 'Parche', 'Si ya tenés el cliente, bajá solo el parche', 'Descargar parche'],
    ['launcher', 'Launcher', 'Se actualiza solo: descargalo una vez', 'Descargar launcher'],
  ] as const)('draws the %s as a smaller, outlined card', async (kind, title, hint, action) => {
    const { fixture } = await show({ kind }, { compact: true });

    expect(screen.getByRole('heading', { level: 2, name: title })).toBeTruthy();
    expect(screen.getByText(hint)).toBeTruthy();
    expect(download(action).getAttribute('data-variant')).toBe('outline');
    expect((fixture.nativeElement as Element).getAttribute('data-size')).toBe('compact');
  });

  it('copies the whole sum and explains what it is for', async () => {
    const { write } = await show();

    fireEvent.click(
      screen.getByRole('button', { name: 'Copiar la suma SHA-256 de Cliente completo' }),
    );

    expect(write).toHaveBeenCalledWith(SUM);
    expect(screen.getByText(SUM)).toBeTruthy();
    expect(screen.getByText('¿Para qué sirve la suma?')).toBeTruthy();
    expect(
      screen.getByText('Sirve para comprobar que el archivo que bajaste es el original.'),
    ).toBeTruthy();
  });
});

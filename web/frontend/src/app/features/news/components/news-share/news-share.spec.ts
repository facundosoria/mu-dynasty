import { signal } from '@angular/core';
import { ClipboardService, ShareService } from '@core';
import { ToastService } from '@shared/ui';
import { fireEvent, render, screen } from '@testing-library/angular';
import { NewsShare } from './news-share';

const URL_OF_NOTE = 'https://mudynasty.example/noticias/gran-apertura';

async function show({ canShare = false, copies = true } = {}) {
  const copy = vi.fn(() => Promise.resolve(copies));
  const share = vi.fn(() => Promise.resolve(true));
  const toast = vi.fn();
  await render(NewsShare, {
    inputs: { title: 'Gran apertura & más', summary: 'Bajada.', url: URL_OF_NOTE },
    providers: [
      { provide: ClipboardService, useValue: { copy } },
      { provide: ShareService, useValue: { canShare: signal(canShare), share } },
      { provide: ToastService, useValue: { show: toast } },
    ],
  });
  const press = async (name: string) => {
    fireEvent.click(screen.getByRole('button', { name }));
    await Promise.resolve();
    await Promise.resolve();
  };
  return { copy, share, toast, press };
}

describe('NewsShare', () => {
  it('copies the address of the note and says so', async () => {
    const { copy, toast, press } = await show();

    await press('Copiar enlace');

    expect(copy).toHaveBeenCalledWith(URL_OF_NOTE);
    expect(toast).toHaveBeenCalledWith('Enlace copiado', 'success');
  });

  it('copies the link for Discord, which has no address to share with', async () => {
    const { copy, toast, press } = await show();

    await press('Discord');

    expect(copy).toHaveBeenCalledWith(URL_OF_NOTE);
    expect(toast).toHaveBeenCalledWith('Enlace copiado: pegalo en Discord', 'success');
  });

  it('says when the browser does not let it copy', async () => {
    const { toast, press } = await show({ copies: false });

    await press('Copiar enlace');

    expect(toast).toHaveBeenCalledWith('No pudimos copiar el enlace', 'danger');
  });

  it('sends the title and the address, encoded, to WhatsApp', async () => {
    await show();

    const link = screen.getByRole('link', { name: 'WhatsApp (se abre en otra pestaña)' });

    expect(link.getAttribute('href')).toBe(
      `https://wa.me/?text=${encodeURIComponent(`Gran apertura & más ${URL_OF_NOTE}`)}`,
    );
    expect(link.getAttribute('target')).toBe('_blank');
    expect(link.getAttribute('rel')).toBe('noopener noreferrer');
  });

  it('offers the share sheet only where there is one', async () => {
    await show();

    expect(screen.queryByRole('button', { name: 'Compartir…' })).toBeNull();
  });

  it('opens the share sheet of the device', async () => {
    const { share, press } = await show({ canShare: true });

    await press('Compartir…');

    expect(share).toHaveBeenCalledWith({
      title: 'Gran apertura & más',
      text: 'Bajada.',
      url: URL_OF_NOTE,
    });
    expect(screen.getAllByRole('listitem')[0]?.textContent).toContain('Compartir…');
  });
});

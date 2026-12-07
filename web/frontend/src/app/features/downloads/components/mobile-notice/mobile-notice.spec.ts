import { signal } from '@angular/core';
import { APP_ENV, ClipboardService, ShareService, ViewportService } from '@core';
import { MotionService } from '@shared/motion';
import { ToastService } from '@shared/ui';
import { fireEvent, render, screen } from '@testing-library/angular';
import { MobileNotice } from './mobile-notice';

const URL_OF_PAGE = 'https://mu.example/descargas';

async function show({ fine = false, wide = false, canShare = false, copies = true } = {}) {
  const share = vi.fn(() => Promise.resolve(true));
  const copy = vi.fn(() => Promise.resolve(copies));
  const toast = vi.fn();
  const view = await render(MobileNotice, {
    providers: [
      { provide: APP_ENV, useValue: { siteOrigin: 'https://mu.example' } },
      { provide: MotionService, useValue: { finePointer: signal(fine) } },
      { provide: ViewportService, useValue: { atLeast: () => signal(wide) } },
      { provide: ShareService, useValue: { canShare: signal(canShare), share } },
      { provide: ClipboardService, useValue: { copy } },
      { provide: ToastService, useValue: { show: toast } },
    ],
  });
  const send = async (): Promise<void> => {
    fireEvent.click(screen.getByRole('button', { name: 'Enviarme el enlace' }));
    await view.fixture.whenStable();
  };
  return { ...view, share, copy, toast, send };
}

describe('MobileNotice', () => {
  it.each([
    ['a mouse', { fine: true }],
    ['a wide screen', { wide: true }],
  ])('draws nothing with %s', async (_case, options) => {
    const { container } = await show(options);

    expect(container.textContent.trim()).toBe('');
  });

  it('warns a phone and offers to send the page through WhatsApp', async () => {
    await show();

    expect(screen.getByText('El juego es para PC con Windows')).toBeTruthy();
    const link = screen.getByRole('link', { name: /Mandármelo por WhatsApp/ });
    expect(link.getAttribute('href')).toBe(
      `https://wa.me/?text=${encodeURIComponent(URL_OF_PAGE)}`,
    );
    expect(link.getAttribute('target')).toBe('_blank');
  });

  it('opens the sheet of the device where there is one', async () => {
    const { send, share, copy, toast } = await show({ canShare: true });

    await send();

    expect(share).toHaveBeenCalledWith({
      title: 'MU Dynasty · Descargas',
      text: '',
      url: URL_OF_PAGE,
    });
    expect(copy).not.toHaveBeenCalled();
    expect(toast).not.toHaveBeenCalled();
  });

  it.each([
    [true, 'Enlace copiado', 'success'],
    [false, 'No pudimos copiar. Copialo a mano.', 'danger'],
  ])('copies the link without a sheet (it works: %s)', async (copies, message, tone) => {
    const { send, copy, toast } = await show({ copies });

    await send();

    expect(copy).toHaveBeenCalledWith(URL_OF_PAGE);
    expect(toast).toHaveBeenCalledWith(message, tone);
  });
});

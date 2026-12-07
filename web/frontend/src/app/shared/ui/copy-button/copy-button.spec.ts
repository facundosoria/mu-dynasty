import { PLATFORM_ID, type Provider } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { fireEvent, render, screen } from '@testing-library/angular';
import { ToastService } from '../toast/toast.service';
import { COPY_HANDLER, CopyButton } from './copy-button';

const { navigator } = globalThis;

async function copy(providers: Provider[] = [], attributes = '') {
  const results: boolean[] = [];
  const shown: unknown[] = [];
  const button = `<button muCopy="mu.example" ${attributes} (copied)="copied($event)">Copiar</button>`;
  await render(button, {
    imports: [CopyButton],
    providers: [
      { provide: ToastService, useValue: { show: (...toast: unknown[]) => shown.push(toast) } },
      ...providers,
    ],
    componentProperties: { copied: (done: boolean) => results.push(done) },
  });
  fireEvent.click(screen.getByRole('button', { name: 'Copiar' }));
  await vi.waitFor(() => {
    expect(results).toHaveLength(1);
  });
  TestBed.tick();
  return { results, shown };
}

const handler = (write: (text: string) => Promise<boolean>): Provider => ({
  provide: COPY_HANDLER,
  useValue: write,
});

function stubClipboard(clipboard: unknown): void {
  Object.defineProperty(navigator, 'clipboard', { configurable: true, value: clipboard });
}

describe('CopyButton', () => {
  afterEach(() => {
    Reflect.deleteProperty(navigator, 'clipboard');
  });

  it('copies with the handler of the application and confirms', async () => {
    const write = vi.fn(() => Promise.resolve(true));

    const { results, shown } = await copy([handler(write)]);

    expect(write).toHaveBeenCalledWith('mu.example');
    expect(results).toEqual([true]);
    expect(shown).toEqual([['Copiado', 'success']]);
  });

  it('confirms with the message it is given', async () => {
    const write = vi.fn(() => Promise.resolve(true));

    const { shown } = await copy([handler(write)], 'muCopyMessage="Suma copiada"');

    expect(shown).toEqual([['Suma copiada', 'success']]);
  });

  it.each([
    ['says no', () => Promise.resolve(false)],
    ['fails', () => Promise.reject(new Error('denied'))],
  ])('tells the player when the handler %s', async (_, write) => {
    const { results, shown } = await copy([handler(write)]);

    expect(results).toEqual([false]);
    expect(shown).toEqual([['No pudimos copiar. Copialo a mano.', 'danger']]);
  });

  it('falls back to the clipboard of the browser', async () => {
    const writeText = vi.fn(() => Promise.resolve());
    stubClipboard({ writeText });

    const { results } = await copy();

    expect(writeText).toHaveBeenCalledWith('mu.example');
    expect(results).toEqual([true]);
  });

  it('reports a browser without clipboard', async () => {
    stubClipboard(undefined);

    expect((await copy()).results).toEqual([false]);
  });

  it('does not look for a clipboard on the server', async () => {
    const writeText = vi.fn();
    stubClipboard({ writeText });

    const { results } = await copy([{ provide: PLATFORM_ID, useValue: 'server' }]);

    expect(results).toEqual([false]);
    expect(writeText).not.toHaveBeenCalled();
  });
});

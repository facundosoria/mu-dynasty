import { fireEvent, render, screen } from '@testing-library/angular';
import { BackToTop } from './back-to-top';

const { document } = globalThis;

describe('BackToTop', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    document.querySelector('main')?.remove();
  });

  it('scrolls to the start and moves the focus to the content', async () => {
    const scrollTo = vi.fn();
    vi.stubGlobal('scrollTo', scrollTo);
    vi.stubGlobal('matchMedia', () => ({ matches: true }));
    const main = document.body.appendChild(document.createElement('main'));
    await render(BackToTop);

    fireEvent.click(screen.getByRole('button', { name: 'Volver arriba' }));

    expect(scrollTo).toHaveBeenCalledWith({ top: 0, behavior: 'auto' });
    expect(document.activeElement).toBe(main);
  });

  it('scrolls also in a page without a main region', async () => {
    const scrollTo = vi.fn();
    vi.stubGlobal('scrollTo', scrollTo);
    await render(BackToTop);

    fireEvent.click(screen.getByRole('button'));

    expect(scrollTo).toHaveBeenCalled();
  });
});

import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { RichText } from './rich-text';

async function show(html: string) {
  const view = await render(RichText, { inputs: { html }, providers: [provideRouter([])] });
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  const link = (name: string): HTMLElement => screen.getByRole('link', { name });
  return { ...view, navigate, link };
}

describe('RichText', () => {
  beforeEach(() => {
    // Angular says in development that it removed something.
    vi.spyOn(console, 'warn').mockImplementation(() => undefined);
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('shows the HTML as running text', async () => {
    const { container } = await show('<h2>Reglas</h2><ul><li>Sin trampas</li></ul>');

    expect(screen.getByRole('heading', { level: 2, name: 'Reglas' })).toBeTruthy();
    expect(screen.getByRole('listitem').textContent).toBe('Sin trampas');
    expect(container.querySelector('.mu-prose')).not.toBeNull();
  });

  it('neither runs nor shows scripts, handlers or script addresses', async () => {
    const { container, link } = await show(
      `<p>Hola</p><script>globalThis.pwned = true</script>
       <img src="x" alt="foto" onerror="globalThis.pwned = true">
       <a href="javascript:globalThis.pwned = true">Trampa</a>`,
    );

    fireEvent.click(link('Trampa'));

    expect(container.querySelector('script')).toBeNull();
    expect(container.textContent).not.toContain('pwned');
    expect(screen.getByRole('img', { name: 'foto' }).hasAttribute('onerror')).toBe(false);
    expect(link('Trampa').getAttribute('href')).toMatch(/^unsafe:/);
    expect((globalThis as { pwned?: boolean }).pwned).toBeUndefined();
  });

  it('puts back the ids of the headings, and only safe ones', async () => {
    await show(
      '<h2 id="uno">Uno</h2><h3>Dos</h3><h4 class="x" id="tres-3">Tres</h4><h2 id="a b">Mal</h2>',
    );

    const ids = screen.getAllByRole('heading').map((heading) => heading.id);

    expect(ids).toEqual(['uno', '', 'tres-3', '']);
  });

  it('follows an internal link with the router', async () => {
    const { navigate, link } = await show('<a href="/wiki/items/x"><strong>Item</strong></a>');

    const followed = fireEvent.click(screen.getByText('Item'));

    expect(followed).toBe(false);
    expect(navigate).toHaveBeenCalledWith('/wiki/items/x');
    expect(link('Item')).toBeTruthy();
  });

  it.each([
    ['<a href="https://example.com">Ir</a>', {}],
    ['<a href="//example.com">Ir</a>', {}],
    ['<a href="#uno">Ir</a>', {}],
    ['<a href="/x" target="_blank">Ir</a>', {}],
    ['<a href="/x">Ir</a>', { ctrlKey: true }],
    ['<a href="/x">Ir</a>', { metaKey: true }],
    ['<a href="/x">Ir</a>', { shiftKey: true }],
    ['<a href="/x">Ir</a>', { altKey: true }],
    ['<a href="/x">Ir</a>', { button: 1 }],
  ])('leaves %s with %o to the browser', async (html, init) => {
    const { navigate, link } = await show(html);
    // Keeps jsdom from trying to navigate.
    const kept: boolean[] = [];
    link('Ir').ownerDocument.addEventListener(
      'click',
      (event) => {
        kept.push(!event.defaultPrevented);
        event.preventDefault();
      },
      { once: true },
    );

    fireEvent.click(link('Ir'), init);

    expect(navigate).not.toHaveBeenCalled();
    expect(kept).toEqual([true]);
  });

  it('ignores clicks that are not on a link', async () => {
    const { navigate } = await show('<p>Texto</p>');

    fireEvent.click(screen.getByText('Texto'));

    expect(navigate).not.toHaveBeenCalled();
  });
});

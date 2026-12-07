import { fireEvent, render, screen } from '@testing-library/angular';
import { LoadMore } from './load-more';

const { document } = globalThis;

async function setup() {
  let requests = 0;
  const base = { loading: false, hasMore: true, count: 10 as number | null };
  const view = await render(
    `<mu-load-more [loading]="loading" [hasMore]="hasMore" [count]="count" (more)="asked()" />`,
    { imports: [LoadMore], componentProperties: { ...base, asked: () => requests++ } },
  );
  await view.fixture.whenStable();
  const set = async (changes: Partial<typeof base>) => {
    await view.rerender({ componentProperties: changes, partialUpdate: true });
    await view.fixture.whenStable();
  };
  return { ...view, set, requests: () => requests };
}

describe('LoadMore', () => {
  it('asks for more', async () => {
    const { requests } = await setup();

    fireEvent.click(screen.getByRole('button', { name: 'Cargar más' }));

    expect(requests()).toBe(1);
    expect(screen.getByRole('status').textContent).toBe('');
  });

  it('is busy while loading, without losing the focus or asking twice', async () => {
    const { set, requests } = await setup();

    await set({ loading: true });
    const button = screen.getByRole<HTMLButtonElement>('button', { name: 'Cargando…' });
    fireEvent.click(button);

    expect(button.getAttribute('aria-busy')).toBe('true');
    expect(button.getAttribute('aria-disabled')).toBe('true');
    expect(button.disabled).toBe(false);
    expect(requests()).toBe(0);
  });

  it('announces how many arrived', async () => {
    const { set } = await setup();

    await set({ count: 25 });
    expect(screen.getByRole('status').textContent).toBe('Se cargaron 15 más. Ya hay 25.');

    await set({ count: 5 });
    expect(screen.getByRole('status').textContent).toBe('');

    await set({ count: null });
    expect(screen.getByRole('status').textContent).toBe('');
  });

  it('moves the focus to the announcement when the button goes away', async () => {
    const { set } = await setup();
    fireEvent.click(screen.getByRole('button'));

    await set({ count: 12, hasMore: false });

    expect(screen.queryByRole('button')).toBeNull();
    expect(document.activeElement).toBe(screen.getByRole('status'));
  });

  it('does not steal the focus if nobody asked', async () => {
    const { set } = await setup();

    await set({ hasMore: false });

    expect(document.activeElement).toBe(document.body);
  });

  it('takes the texts of a list that names what it loads', async () => {
    const announce = (added: number, total: number) =>
      `Llegaron ${String(added)} de ${String(total)}`;
    const view = await render(
      `<mu-load-more [hasMore]="true" [count]="count" buttonLabel="Cargar más noticias"
        [announce]="announce" />`,
      { imports: [LoadMore], componentProperties: { count: 12, announce } },
    );
    await view.fixture.whenStable();

    await view.rerender({ componentProperties: { count: 15 }, partialUpdate: true });
    await view.fixture.whenStable();

    expect(screen.getByRole('button', { name: 'Cargar más noticias' })).toBeTruthy();
    expect(screen.getByRole('status').textContent).toBe('Llegaron 3 de 15');
  });
});

import { fireEvent, render, screen } from '@testing-library/angular';
import { SearchInput } from './search-input';

const { document } = globalThis;

async function setup() {
  const searches: unknown[] = [];
  let touches = 0;
  const view = await render(
    `<mu-search-input
       label="Buscar"
       [debounce]="200"
       (search)="searched($event)"
       (touch)="touched()"
     />`,
    {
      imports: [SearchInput],
      componentProperties: {
        searched: (query: unknown) => searches.push(query),
        touched: () => touches++,
      },
    },
  );
  const box = screen.getByRole<HTMLInputElement>('searchbox', { name: 'Buscar' });
  const type = async (value: string) => {
    fireEvent.input(box, { target: { value } });
    view.fixture.detectChanges();
    await Promise.resolve();
  };
  return { ...view, box, searches, type, touches: () => touches };
}

describe('SearchInput', () => {
  // RxJS timers run on setInterval; Angular's own scheduling keeps the real clock.
  beforeEach(() => vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval', 'Date'] }));
  afterEach(() => vi.useRealTimers());

  it('is a search box that offers the search key', async () => {
    const { box } = await setup();

    expect(box.type).toBe('search');
    expect(box.getAttribute('enterkeyhint')).toBe('search');
    expect(screen.queryByRole('button', { name: 'Limpiar búsqueda' })).toBeNull();
  });

  it('searches once the player stops typing for the given time', async () => {
    const { searches, type } = await setup();

    await type('dra');
    vi.advanceTimersByTime(150);
    await type('dragon');
    vi.advanceTimersByTime(199);
    expect(searches).toEqual([]);

    vi.advanceTimersByTime(1);
    expect(searches).toEqual(['dragon']);
  });

  it('searches at once with Enter and drops the waiting search', async () => {
    const { box, searches, type } = await setup();

    await type('kris');
    fireEvent.keyDown(box, { key: 'Enter' });
    vi.advanceTimersByTime(500);

    expect(searches).toEqual(['kris']);
  });

  it('ignores the native search event of the browser', async () => {
    const { box, searches } = await setup();

    fireEvent(box, new Event('search', { bubbles: true }));

    expect(searches).toEqual([]);
  });

  it('clears with a named button and keeps the focus in the box', async () => {
    const { box, searches, type, fixture } = await setup();
    await type('kris');

    fireEvent.click(screen.getByRole('button', { name: 'Limpiar búsqueda' }));
    fixture.detectChanges();

    expect(box.value).toBe('');
    expect(document.activeElement).toBe(box);
    expect(searches).toEqual(['']);
  });

  it('counts as touched when the focus leaves', async () => {
    const { box, touches } = await setup();

    fireEvent.focusOut(box);

    expect(touches()).toBe(1);
  });
});

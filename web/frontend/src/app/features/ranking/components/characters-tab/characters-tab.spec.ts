import { fireEvent, screen, within } from '@testing-library/angular';
import {
  buildCharacterRankEntry,
  buildCharacterRankingPage,
} from '../../../../../testing/factories';
import { DEFERRED_TAB, places, settle, showRanking } from '../../ranking.testing';
import { HIGHLIGHT_MS } from './searched-row';

const LIST = '/api/ranking/characters';

const full = (page = 1) =>
  buildCharacterRankingPage({
    page,
    items: places((page - 1) * 50 + 1, 6),
    totalItems: 240,
    totalPages: 5,
  });

const table = () => screen.getByRole('table', { name: 'Ranking de personajes' });
const rowNames = () =>
  within(table())
    .getAllByRole('rowheader')
    .map((cell) => cell.textContent.trim());
const headers = () =>
  within(table())
    .getAllByRole('columnheader')
    .map((cell) => cell.textContent.replace(/[#\s]+/g, ''));
const podium = () => screen.queryByRole('list', { name: 'Podio' });
const online = () => screen.queryByRole('button', { name: 'Solo en línea' });

describe('CharactersTab', () => {
  const scroll = vi.fn();

  beforeEach(() => {
    Element.prototype.scrollIntoView = scroll;
  });

  afterEach(() => {
    Reflect.deleteProperty(Element.prototype, 'scrollIntoView');
  });

  it('puts the first three on the podium and starts the table at the fourth', async () => {
    const { answer, host } = await showRanking();
    await vi.waitFor(() => {
      expect(host.querySelector('mu-characters-tab mu-ranking-skeleton')).toBeTruthy();
    }, DEFERRED_TAB);

    const params = await answer(LIST, full());

    expect(params).toEqual({ page: '1', size: '50' });
    expect(
      within(screen.getByRole('list', { name: 'Podio' })).getAllByRole('listitem'),
    ).toHaveLength(3);
    expect(rowNames()).toEqual(['Heroe4', 'Heroe5', 'Heroe6']);
    expect(headers()).toEqual([
      'Puesto',
      'Personaje',
      'Clase',
      'Nivel',
      'Master',
      'Guild',
      'Estado',
    ]);
    expect(screen.getByRole('navigation', { name: 'Páginas del ranking' })).toBeTruthy();
    expect(screen.getByText('Actualizado', { exact: false })).toBeTruthy();
  });

  it('has no podium after the first page, and keeps the table while the next one comes', async () => {
    const { answer, press, location, host } = await showRanking();
    await answer(LIST, full());

    await press(screen.getByRole('button', { name: 'Página 2' }));

    expect(rowNames()).toHaveLength(3);
    expect(host.querySelector('mu-async-view')?.getAttribute('aria-busy')).toBe('true');
    expect(host.querySelector('mu-ranking-skeleton')).toBeNull();

    const params = await answer(LIST, full(2));
    expect(params).toEqual({ page: '2', size: '50' });
    expect(location()).toBe('/ranking?pagina=2');
    expect(podium()).toBeNull();
    expect(rowNames()[0]).toBe('Heroe51');
    expect(rowNames()).toHaveLength(6);
  });

  it('filters by class, back on the first page', async () => {
    const { answer, press, location } = await showRanking('/ranking?pagina=2');
    await answer(LIST, full(2));

    await press(screen.getByRole('button', { name: 'Fairy Elf' }));
    const params = await answer(LIST, full());

    expect(params).toEqual({ class: 'elf', page: '1', size: '50' });
    expect(location()).toBe('/ranking?clase=elf');
    expect(screen.getByRole('button', { name: 'Fairy Elf', pressed: true })).toBeTruthy();
  });

  it('hides the podium with only the online ones', async () => {
    const { answer, press, location } = await showRanking();
    await answer(LIST, full());

    await press(screen.getByRole('button', { name: 'Solo en línea' }));
    const params = await answer(LIST, full());

    expect(params).toEqual({ online: 'true', page: '1', size: '50' });
    expect(location()).toBe('/ranking?online=true');
    expect(podium()).toBeNull();
    expect(rowNames()).toHaveLength(6);
  });

  it('drops the state column and the toggle when nobody knows who is online', async () => {
    const { answer } = await showRanking('/ranking?online=true');

    await answer(LIST, { ...full(), onlineKnown: false });

    expect(headers()).not.toContain('Estado');
    expect(online()).toBeNull();
    // The filter of the URL is ignored: the podium is there.
    expect(podium()).toBeTruthy();
  });

  it('points at the searched row for three seconds of the clock', async () => {
    // Faked before the page, so that the clock of the application ticks with it.
    vi.useFakeTimers({ toFake: ['Date', 'setInterval', 'clearInterval'] });
    try {
      const { answer, press, host } = await showRanking();
      await answer(LIST, full());
      fireEvent.input(screen.getByRole('searchbox', { name: 'Buscar personaje' }), {
        target: { value: 'Heroe5' },
      });
      await press(screen.getByRole('button', { name: 'Ir al puesto' }));
      await answer(`${LIST}/Heroe5`, buildCharacterRankEntry({ name: 'Heroe5', rank: 5 }));

      const pointed = () => [...host.querySelectorAll('tr[aria-current="true"]')];
      expect(pointed().map((row) => row.textContent)).toEqual([expect.stringContaining('Heroe5')]);
      expect(scroll).toHaveBeenCalled();

      await vi.advanceTimersByTimeAsync(HIGHLIGHT_MS - 1000);
      await settle();
      expect(pointed()).toHaveLength(1);
      // The clock ticks once a second: the first tick past the time comes within two more.
      await vi.advanceTimersByTimeAsync(2000);
      await settle();
      expect(pointed()).toHaveLength(0);
    } finally {
      vi.useRealTimers();
    }
  });

  it('offers to remove the filters that leave nobody', async () => {
    const { answer, press, location } = await showRanking('/ranking?clase=rf');
    await answer(LIST, buildCharacterRankingPage({ items: [], totalItems: 0, totalPages: 0 }));
    expect(screen.getByText('Ningún personaje coincide con esos filtros')).toBeTruthy();

    await press(screen.getByRole('button', { name: 'Quitar filtros' }));
    await answer(LIST, full());

    expect(location()).toBe('/ranking');
  });

  it('says that there is nobody yet in an open server', async () => {
    const { answer } = await showRanking();

    await answer(LIST, buildCharacterRankingPage({ items: [], totalItems: 0, totalPages: 0 }));

    expect(screen.getByText('Todavía no hay personajes en el ranking')).toBeTruthy();
    expect(screen.queryByRole('button', { name: 'Quitar filtros' })).toBeNull();
  });

  it.each([
    [false, 'Fecha a confirmar'],
    [true, 'Apertura: 15 de enero de 2027'],
  ])('says when it starts before the opening, confirmed: %s', async (confirmed, text) => {
    const { answer, host } = await showRanking('/ranking', {
      phase: 'pre-launch',
      confirmed,
      opensAt: '2027-01-16T00:00:00Z',
      serverTime: '2026-12-01T00:00:00Z',
    });

    await answer(LIST, buildCharacterRankingPage({ items: [], totalItems: 0, totalPages: 0 }));

    expect(screen.getByText('El ranking arranca con la apertura')).toBeTruthy();
    expect(screen.getByText(text)).toBeTruthy();
    expect(screen.getAllByRole('tab')).toHaveLength(3);
    expect(host.querySelector('mu-ranking-chips')).toBeNull();
    expect(screen.queryByRole('searchbox')).toBeNull();
  });

  it('counts down to the opening while nobody is ranked before it', async () => {
    const { answer, host } = await showRanking('/ranking', {
      phase: 'pre-launch',
      opensAt: '2027-01-16T00:00:00Z',
      serverTime: '2027-01-13T22:00:00Z',
    });

    await answer(LIST, buildCharacterRankingPage({ items: [], totalItems: 0, totalPages: 0 }));

    const timer = screen.getByRole('timer', { name: 'Falta para la apertura' });
    expect(host.querySelector('mu-countdown')?.getAttribute('data-size')).toBe('md');
    expect(timer.parentElement?.textContent).toContain('Falta para la apertura: 2 días, 2 horas');
  });

  it('counts nothing down in an open server that has nobody yet', async () => {
    const { answer } = await showRanking();

    await answer(LIST, buildCharacterRankingPage({ items: [], totalItems: 0, totalPages: 0 }));

    expect(screen.queryByRole('timer')).toBeNull();
  });

  it('offers the first page to an address past the last one', async () => {
    const { answer, press, location } = await showRanking('/ranking?pagina=99');
    await answer(
      LIST,
      buildCharacterRankingPage({ page: 99, items: [], totalPages: 5, totalItems: 240 }),
    );

    await press(screen.getByRole('button', { name: 'Ir a la primera página' }));

    expect(location()).toBe('/ranking');
  });

  it('shows the default error and asks again', async () => {
    const { fail, press, answer } = await showRanking();
    await fail(LIST, 500);

    await press(screen.getByRole('button', { name: 'Reintentar' }));
    await answer(LIST, full());

    expect(table()).toBeTruthy();
  });
});

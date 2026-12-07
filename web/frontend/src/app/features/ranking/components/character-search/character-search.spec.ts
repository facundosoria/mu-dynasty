import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { problemInterceptor } from '@core';
import type { CharacterRankEntry, ClassFamily, ProblemDetail } from '@data-access/models';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  buildCharacterRankEntry,
  buildCharacterRankingPage,
  buildProblemDetail,
} from '../../../../../testing/factories';
import { places, settle, showRanking } from '../../ranking.testing';
import { CharacterSearch } from './character-search';

const LIST = '/api/ranking/characters';
const MISSING = 'No encontramos a ese personaje en el ranking';

const search = () => screen.getByRole('searchbox', { name: 'Buscar personaje' });
const type = (name: string) => fireEvent.input(search(), { target: { value: name } });
const press = async () => {
  fireEvent.click(screen.getByRole('button', { name: 'Ir al puesto' }));
  await settle();
};

/** The search on its own: the whole page is only drawn for what happens outside of it. */
async function show(family?: ClassFamily) {
  const found: CharacterRankEntry[] = [];
  const view = await render(CharacterSearch, {
    inputs: { family },
    on: { found: (entry: CharacterRankEntry) => found.push(entry) },
    providers: [
      provideHttpClient(withInterceptors([problemInterceptor])),
      provideHttpClientTesting(),
    ],
  });
  const http = TestBed.inject(HttpTestingController);
  const asked = (path: string) => http.expectOne((request) => request.url === path);
  const answer = async (path: string, body: object) => {
    const request = asked(path);
    request.flush(body);
    await settle();
    return Object.fromEntries(
      request.request.params.keys().map((key) => [key, request.request.params.get(key)]),
    );
  };
  const fail = async (path: string, status: number, code: ProblemDetail['code'] = 'unexpected') => {
    asked(path).flush(buildProblemDetail({ status, code }), { status, statusText: 'Error' });
    await settle();
  };
  return { http, found, answer, fail, host: view.fixture.nativeElement as HTMLElement };
}

describe('CharacterSearch', () => {
  it('searches with Enter too, and encodes what goes in the address', async () => {
    const { answer, found } = await show('dk');
    type('a/b?c');

    fireEvent.keyDown(search(), { key: 'Enter' });
    await settle();
    const entry = buildCharacterRankEntry({ rank: 2 });

    expect(await answer(`${LIST}/a%2Fb%3Fc`, entry)).toEqual({ class: 'dk' });
    expect(found).toEqual([entry]);
  });

  it('says that there is no such character, and finds nobody', async () => {
    const { fail, found, http } = await show();
    type('Nadie');
    await press();

    await fail(`${LIST}/Nadie`, 404, 'not-found');

    expect(screen.getByText(MISSING)).toBeTruthy();
    expect(found).toEqual([]);

    // The same name again asks again.
    await press();
    await fail(`${LIST}/Nadie`, 404, 'not-found');
    // Another name takes the message away.
    type('Nadi');
    await settle();
    expect(screen.queryByText(MISSING)).toBeNull();
    http.verify();
  });

  it('tells a failure apart from a missing character', async () => {
    const { fail } = await show();
    type('Korven');
    await press();

    await fail(`${LIST}/Korven`, 500);

    expect(screen.getByText('No pudimos buscar. Probá de nuevo.')).toBeTruthy();
  });

  it.each(['NombreMuyLargo', '..', '.'])('does not ask for «%s»', async (name) => {
    const { http } = await show();
    type(name);

    await press();

    expect(screen.getByText(MISSING)).toBeTruthy();
    http.verify();
  });

  it('does nothing without a name', async () => {
    const { http, host } = await show();
    type('   ');

    await press();

    http.verify();
    expect(host.textContent).not.toContain(MISSING);
  });

  it('asks for the place within the class on screen, and the page goes to it', async () => {
    const page = await showRanking('/ranking?clase=dk');
    await page.answer(LIST, buildCharacterRankingPage({ items: places(1, 5), totalPages: 5 }));
    type(' Korven ');

    await press();
    const params = await page.answer(
      `${LIST}/Korven`,
      buildCharacterRankEntry({ name: 'Korven', rank: 57 }),
    );

    expect(params).toEqual({ class: 'dk' });
    expect(page.location()).toBe('/ranking?clase=dk&pagina=2');
    await page.answer(
      LIST,
      buildCharacterRankingPage({ page: 2, items: places(51, 5), totalPages: 5 }),
    );
    expect(screen.getByText('Korven está en el puesto 57')).toBeTruthy();
  });
});
